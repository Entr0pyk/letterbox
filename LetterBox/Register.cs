using MySql.Data.MySqlClient;

namespace LetterBox;
public partial class Register : Form
{
    
    public Register()
    {
        InitializeComponent();
        if (File.Exists("letterbox.ico"))
            Icon = new Icon("letterbox.ico");
        textBox4.UseSystemPasswordChar = true;
        AcceptButton = btnRegister;
        textBox1.MaxLength = textBox2.MaxLength = 50;
        textBox3.MaxLength = 255;
    }

    private void btnRegister_Click(object sender, EventArgs e)
    {
        string mail = textBox3.Text.Trim();
        if (string.IsNullOrWhiteSpace(textBox1.Text) || string.IsNullOrWhiteSpace(textBox2.Text) || string.IsNullOrWhiteSpace(textBox4.Text) || comboBox1.SelectedItem == null)
        {
            MessageBox.Show(this, "Tüm alanları doldur.");
            return;
        }

        if (!System.Net.Mail.MailAddress.TryCreate(mail, out var address) || address.Address != mail)
        {
            MessageBox.Show(this, "Geçerli bir e-posta adresi gir.");
            return;
        }

        try
        {
            using var db = DatabaseConnection.GetConnection();
            db.Open();
            using var cmd = new MySqlCommand("""
                INSERT INTO users(first_name,last_name,user_mail,pswrd,fav_genre)
                SELECT @first,@last,@mail,@password,@genre
                WHERE NOT EXISTS (SELECT 1 FROM users WHERE user_mail=@mail)
                """, db);
            cmd.Parameters.AddWithValue("@first", textBox1.Text.Trim());
            cmd.Parameters.AddWithValue("@last", textBox2.Text.Trim());
            cmd.Parameters.AddWithValue("@mail", mail);
            cmd.Parameters.AddWithValue("@password", Passwords.Encode(textBox4.Text));
            cmd.Parameters.AddWithValue("@genre", comboBox1.Text);
            if (cmd.ExecuteNonQuery() == 0)
            {
                MessageBox.Show(this, "Bu e-posta zaten kayıtlı.");
                return;
            }

            MessageBox.Show(this, "Hesabın oluşturuldu.");
            Close();
        }
        catch (MySqlException ex)
        {
            MessageBox.Show(this, ex.Number == 1062 ? "Bu e-posta zaten kayıtlı." : "Kayıt yapılamadı. MySQL bağlantısını kontrol et.");
        }
    }
}
