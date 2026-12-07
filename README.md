# LetterBox Film Archive

LetterBox is a Turkish-language Windows desktop application for keeping a personal film diary. Search for a film, add it to your archive, rate it, write a review, or organize it into a list. The profile brings together four favorite films, recent activity, and a rating distribution.

## Requirements

- Windows with a .NET SDK that can build `net9.0-windows` and the .NET 9 Windows Desktop Runtime.
- MySQL Server 8.0 and a MySQL client such as Workbench.
- An optional TMDB API Read Access Token for online movie search and artwork. A five-film sample catalog is available without a token. MySQL is required in both modes.

## Set up the database

1. Open [database/schema.sql](database/schema.sql) in MySQL Workbench and execute it on your local server with an account that can create databases and tables. It creates the `userdata` database and eight empty tables.
2. Create a dedicated MySQL account for the application and grant it `SELECT`, `INSERT`, `UPDATE`, and `DELETE` on `userdata.*`.
3. Create `LetterBox/database.local.txt` with a single connection string. Replace the user and password placeholders with your local MySQL credentials.

```text
Server=localhost;Database=userdata;Uid=YOUR_DB_USER;Pwd=YOUR_DB_PASSWORD;
```

The build copies this ignored file beside the executable. You can also supply the connection string through the `LETTERBOX_DB` environment variable, which takes precedence over the file.

## Run the application

From the repository root in PowerShell:

```powershell
dotnet build LetterBox.sln -c Release
dotnet run --project LetterBox/LetterBox.csproj -c Release --no-build
```

Register an account on the sign-in screen, sign in, and search for **Inception** to try the sample catalog. Add it to your archive, then open the film to save a rating and review.

To enable online search, set `TMDB_READ_TOKEN` to your own TMDB API Read Access Token before launching the app. Online metadata and artwork are provided by The Movie Database (TMDB). This project is not endorsed or certified by TMDB.

## Source layout

| Path | Contents |
| --- | --- |
| [LetterBox/](LetterBox/) | Windows Forms application, sign-in, catalog, and archive data access |
| [LetterBox/Views/](LetterBox/Views/) | Film, profile, list, and settings views |
| [database/schema.sql](database/schema.sql) | MySQL schema for a fresh installation |
