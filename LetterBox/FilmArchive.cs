using MySql.Data.MySqlClient;

namespace LetterBox;
internal sealed record FilmList(int Id, string Name, int Count)
{
    public override string ToString() => $"{Name} ({Count})";
}

internal sealed record Entry(Film Film, int Rating, string Review, int Slot);
internal sealed record Profile(string Name, string Mail, string Genre);
internal sealed class FilmArchive(int userId)
{
    internal const int FavoriteLimit = 4;
    private const string Fields = "f.id,f.title,f.release_year,f.poster,f.overview";
    private MySqlCommand Command(MySqlConnection db, string sql, MySqlTransaction? tx, params object[] values)
    {
        var cmd = new MySqlCommand(sql, db, tx);
        cmd.Parameters.AddWithValue("@user", userId);
        for (int i = 0; i < values.Length; i++)
            cmd.Parameters.AddWithValue("@p" + i, values[i]);
        return cmd;
    }

    private List<T> Read<T>(string sql, Func<MySqlDataReader, T> map, params object[] values)
    {
        using var db = DatabaseConnection.GetConnection();
        db.Open();
        using var cmd = Command(db, sql, null, values);
        using var reader = cmd.ExecuteReader();
        var result = new List<T>();
        while (reader.Read())
            result.Add(map(reader));
        return result;
    }

    private static Film MapFilm(MySqlDataReader r) => new(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4));
    internal List<Entry> Movies() => Read("SELECT " + Fields + ",COALESCE(u.rating,0),COALESCE(u.review,''),COALESCE(u.favorite_slot,0) FROM user_films u JOIN films f ON f.id=u.film_id WHERE u.user_id=@user ORDER BY u.added_at DESC,f.id", r => new Entry(MapFilm(r), r.GetInt32(5), r.GetString(6), r.GetInt32(7)));
    internal List<FilmList> Lists() => Read("SELECT l.id,l.name,COUNT(i.film_id) FROM film_lists l LEFT JOIN list_films i ON i.list_id=l.id WHERE l.user_id=@user GROUP BY l.id,l.name ORDER BY l.name", r => new FilmList(r.GetInt32(0), r.GetString(1), r.GetInt32(2)));
    internal List<Film> InList(int list) => Read("SELECT " + Fields + " FROM films f JOIN list_films i ON i.film_id=f.id JOIN film_lists l ON l.id=i.list_id WHERE l.user_id=@user AND l.id=@p0 ORDER BY f.title", MapFilm, list);
    internal Profile Account() => Read("SELECT CONCAT_WS(' ',first_name,last_name),user_mail,COALESCE(fav_genre,'') FROM users WHERE id=@user", r => new Profile(r.GetString(0), r.GetString(1), r.GetString(2))).Single();
    internal byte[]? ProfilePhoto() => Read("SELECT photo FROM profile_photos WHERE user_id=@user",
        r => (byte[])r.GetValue(0)).SingleOrDefault();

    internal void SetProfilePhoto(byte[]? photo)
    {
        using var db = DatabaseConnection.GetConnection();
        db.Open();
        using var command = photo is null
            ? Command(db, "DELETE FROM profile_photos WHERE user_id=@user", null)
            : Command(db, "INSERT INTO profile_photos(user_id,photo) VALUES(@user,@p0) ON DUPLICATE KEY UPDATE photo=@p0", null, photo);
        command.ExecuteNonQuery();
    }

    internal sealed record FeedItem(DateTime Date, string Description, int Rating, string? Review);
    internal List<FeedItem> Activity() => Read("""
        SELECT a.happened_at, a.description, COALESCE(r.rating,0), r.review
        FROM film_activity a LEFT JOIN activity_reviews r ON r.activity_id=a.id
        WHERE a.user_id=@user ORDER BY a.id DESC LIMIT 15
        """, r => new FeedItem(r.GetDateTime(0), r.GetString(1), r.GetInt32(2), r.IsDBNull(3) ? null : r.GetString(3)));

    // Serialize edits for this account and commit the activity entry with the change.
    private void Change(string activity, Func<Func<string, object[], int>, bool> edit, int rating = 0, string? review = null)
    {
        using var db = DatabaseConnection.GetConnection();
        db.Open();
        using var tx = db.BeginTransaction();
        using var account = Command(db, "SELECT id FROM users WHERE id=@user FOR UPDATE", tx);
        if (account.ExecuteScalar()is null)
            throw new InvalidOperationException("Hesap bulunamadı.");
        int Run(string sql, object[] values)
        {
            using var cmd = Command(db, sql, tx, values);
            return cmd.ExecuteNonQuery();
        }

        if (edit(Run))
        {
            Run("INSERT INTO film_activity(user_id,description) VALUES(@user,@p0)", [activity]);
            if (review != null)
                Run("INSERT INTO activity_reviews(activity_id,rating,review) VALUES(LAST_INSERT_ID(),@p0,@p1)", [rating,review]);
        }
        tx.Commit();
    }

    internal void Add(Film film, FilmList? list = null) => Change(list is null ? $"{film.Title} arşive eklendi." : $"{film.Title}, {list.Name} listesine eklendi.", run =>
    {
        run("INSERT INTO films VALUES(@p0,@p1,@p2,@p3,@p4) ON DUPLICATE KEY UPDATE title=@p1,poster=IF(@p3='',poster,@p3),overview=IF(@p4='',overview,@p4)", [film.Id, film.Title, film.Year, film.Poster, film.Overview]);
        return list is null ? run("INSERT INTO user_films(user_id,film_id) SELECT @user,@p0 WHERE NOT EXISTS(SELECT 1 FROM user_films WHERE user_id=@user AND film_id=@p0)", [film.Id]) > 0 : run("INSERT INTO list_films SELECT id,@p1 FROM film_lists WHERE user_id=@user AND id=@p0 AND NOT EXISTS(SELECT 1 FROM list_films WHERE list_id=@p0 AND film_id=@p1)", [list.Id, film.Id]) > 0;
    });
    internal void Remove(Film film, FilmList? list) => Change(list is null ? $"{film.Title} arşivden çıkarıldı." : $"{film.Title}, {list.Name} listesinden çıkarıldı.", run => list is null ? run("DELETE FROM user_films WHERE user_id=@user AND film_id=@p0", [film.Id]) > 0 : run("DELETE i FROM list_films i JOIN film_lists l ON l.id=i.list_id WHERE l.user_id=@user AND l.id=@p0 AND i.film_id=@p1", [list.Id, film.Id]) > 0);
    internal void Review(Film film, int rating, string review) => Change($"{film.Title} değerlendirmesi güncellendi.", run => run("UPDATE user_films SET rating=NULLIF(@p1,0), review=@p2 WHERE user_id=@user AND film_id=@p0", [film.Id, rating, review]) > 0, rating, review);
    internal void SaveList(string name, FilmList? list) => Change(list is null ? $"{name} listesi oluşturuldu." : $"Listenin adı {name} olarak değiştirildi.", run => list is null ? run("INSERT INTO film_lists(user_id,name) VALUES(@user,@p0)", [name]) > 0 : run("UPDATE film_lists SET name=@p0 WHERE user_id=@user AND id=@p1", [name, list.Id]) > 0);
    internal void DeleteList(FilmList list) => Change($"{list.Name} listesi silindi.", run => run("DELETE FROM film_lists WHERE user_id=@user AND id=@p0", [list.Id]) > 0);
    internal void Favorites(IReadOnlyList<Film?> slots) => Change("Favori filmler güncellendi.", run =>
    {
        if (slots.Count != FavoriteLimit || slots.OfType<Film>().DistinctBy(f => f.Id).Count() != slots.OfType<Film>().Count())
            throw new InvalidOperationException("Her sıraya farklı bir film seç.");
        run("UPDATE user_films SET favorite_slot=NULL WHERE user_id=@user AND favorite_slot IS NOT NULL", []);
        for (int i = 0; i < slots.Count; i++)
            if (slots[i] is Film film && run("UPDATE user_films SET favorite_slot=@p1 WHERE user_id=@user AND film_id=@p0", [film.Id, i + 1]) != 1)
                throw new InvalidOperationException("Film artık arşivde bulunmuyor.");
        return true;
    });
    internal sealed record CommunityReview(Film Film, string UserName, int Rating, string Review);

    internal List<CommunityReview> Recommendations() => Read("""
        SELECT f.id, f.title, f.release_year, f.poster, f.overview,
               CONCAT_WS(' ', usr.first_name, usr.last_name),
               COALESCE(u.rating, 0),
               COALESCE(u.review, '')
        FROM user_films u
        JOIN films f ON f.id = u.film_id
        JOIN users usr ON usr.id = u.user_id
        WHERE u.user_id != @user
          AND (u.rating IS NOT NULL OR TRIM(COALESCE(u.review, '')) <> '')
        ORDER BY u.added_at DESC, u.film_id DESC
        LIMIT 12
        """, r => new CommunityReview(
            MapFilm(r),
            r.GetString(5),
            r.GetInt32(6),
            r.GetString(7)));

}
