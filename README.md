# Examer (Матурник)

A site where Bulgarian students practise for the matura with exams from past years. They pick a subject and a year, solve
the exam, and see their points and every mistake. Admins add exams by hand or from Excel and manage the users.

Built with .NET 11, Blazor, PostgreSQL 18 and Tailwind CSS 4.

## Run it in Docker

```sh
cp .env.example .env     # then set the passwords in .env
docker compose up --build
```

Open <http://localhost:8080>. The first start creates the database, the subjects, the past exams in `data/exams` and the first
admin, whose name is `admin` and whose password is `ADMIN_PASSWORD` in `.env`. Emails are not sent here. To read one, such as the link that confirms a new account, run
`docker compose logs web`.

`docker compose down` stops it and keeps the data. `docker compose down -v` also deletes the data.

To put the site online, see [docs/deploy-monsterasp.md](docs/deploy-monsterasp.md) for cheap hosting or
[docs/deploy.md](docs/deploy.md) for your own server.

## Work on it

You need the .NET 11 SDK, Node 22 or newer, and Docker for the database and the tests.

```sh
docker run -d --name examer-dev -p 127.0.0.1:5432:5432 \
  -e POSTGRES_DB=examer -e POSTGRES_USER=examer -e POSTGRES_PASSWORD=examer postgres:18
dotnet watch --project src/OnlineExamer.Web
```

The first admin is then `admin` with the password in `appsettings.Development.json`.

The build makes the CSS. To see style changes live, also run `npm run css:watch` in `src/OnlineExamer.Web`.

### Tests

```sh
dotnet test
```

The tests start their own PostgreSQL in Docker. The browser tests need Chrome or Chromium: set `CHROMIUM_PATH` to its
executable.

| Project | What it checks |
| --- | --- |
| `OnlineExamer.UnitTests` | Scoring, the Excel reader, naming rules, components, and that every admin page is locked |
| `OnlineExamer.IntegrationTests` | Services, sign-in and access rules on a real database |
| `OnlineExamer.EndToEndTests` | Two students solving the same exam at once, the admin forms, and page widths, in a browser |

### Change the database

Edit the entities, then add a migration. The app applies it at the next start.

```sh
dotnet tool install --global dotnet-ef
dotnet ef migrations add <Name> --project src/OnlineExamer.Infrastructure --startup-project src/OnlineExamer.Web \
  --output-dir Persistence/Migrations
```

## Where things are

| Path | Holds |
| --- | --- |
| `src/OnlineExamer.Domain` | Subjects, exams, questions, attempts and the scoring rules |
| `src/OnlineExamer.Application` | What the site can do. Each service checks who is calling |
| `src/OnlineExamer.Infrastructure` | Database, accounts, Excel, email and the starting data |
| `src/OnlineExamer.Web/Components` | Layout and reusable components |
| `src/OnlineExamer.Web/Features` | The pages, one folder for each feature, with `Pages`, `Components` and `Models` inside |
| `data/exams` | The past exams as Excel files. They are not in the image |
| `deploy` | HTTPS, backups and scripts for the server. See [docs/deploy.md](docs/deploy.md), or [docs/deploy-monsterasp.md](docs/deploy-monsterasp.md) for shared hosting |
| `docs/exam-papers` | The original exam papers as PDF. They are not in the image |

Each class, interface and enum has its own file, named after it. What a service returns or takes is in the `Models` folder next
to it. Components with logic keep it in a `.razor.cs` file. A short `@code` block is only for parameters and small helpers.

Every page in `Features/Admin` needs the Admin role, because `Features/Admin/_Imports.razor` sets it for the folder.

## Search engines

The home page, `/izpiti`, and the pages for each subject and exam are public. They show the first three questions of an exam
without the answers. Solving needs an account. `/sitemap.xml` and `/robots.txt` are built by the app, so new exams appear by
themselves. A new public page needs a `<PageMeta>` with its title, description and path.

After publishing the site, set `Site:Url`, then add the sitemap in
[Google Search Console](https://search.google.com/search-console).

## Excel format

The file is named `Subject_Year.xlsx`, such as `География_2019.xlsx`. If a subject has several exams in a year, the others
also have an edition: `География_2019_август.xlsx`. Row 1 holds headings.

| Column | Value |
| --- | --- |
| A | Question |
| B to E | Answers |
| F | Number of the correct answer. For several: `1, 3`. For an open question, the accepted answers (see below) |
| G | Points |
| H | `1` for one correct answer, `0` for several |
| I | Not used |
| J | Image address (`https://`, or `/exam-images/` for the pictures in the repository), optional |
| K | The official answer to an open question, as the student sees it |
| L | Image address of the official answer, optional |

A row with no answers in B to E is an open question, or a reading text if it starts with `ТЕКСТ`.

An open question with points in G can be answered on the site. Column F then holds the accepted answers, one line for each
part:

```text
А) Дунав | река Дунав
Б) 2 ; 4
В) 3 > 1 > 2
```

` | ` separates equally good answers, ` ; ` several answers in any order, and ` > ` several answers in a fixed order. Capital
letters, spaces, punctuation and Latin letters in place of Cyrillic ones make no difference, but spelling does. Words in
brackets after a space can be left out if one has at least three letters, as in `second (in the competition)`. Brackets with numbers or formulas, as in `c(B2)`, are needed. Without
accepted answers the student compares their text with column K or L after submitting and gives the points. To show a box for
each part in that case, put only the labels in F (`А)`, `Б)`). An open question without points, such as an essay, is for paper.

## Past exams

`data/exams` has the matura exams from 2009 to 2026 as Excel files, and `src/OnlineExamer.Web/exam-images` has their pictures.
The files hold the correct answers and are not part of the app: it reads them from the folder in `ExamFiles:Path` at startup and
keeps the exams in the database. Your own computer does that by itself. On a server they are
[loaded once](docs/deploy.md#4-load-the-exams-once).

Only new and changed files are loaded, so the first start takes about half a minute longer. A changed file updates its exam and
keeps the students' answers. An exam that an admin deletes does not come back. To add an exam for everyone, put its file in that
folder.

The questions and the answers come from the papers on the
[ministry's page](https://www.mon.bg/obshto-obrazovanie/darzhavni-zrelostni-izpiti-dzi/izpitni-materiali-za-dzi-po-predmeti/).
A question is a picture when its text can't show it, such as a formula. Listening tasks are left out, because there is no
recording. Points are whole numbers, so a question that gives 1.5 points in the paper gives 1 here.

## Settings

Any value in `appsettings.json` can be replaced with an environment variable, such as `Email__Password`.

| Setting | Meaning |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | PostgreSQL connection |
| `Admin:Email`, `Admin:Password` | The first admin, whose name is `admin`. Needed only for the first start with an empty database |
| `Email:Host`, `Email:Port`, `Email:UserName`, `Email:Password` | The mail server of any provider. The port is 587 if it is not set |
| `Email:SenderAddress` | All mail comes from this address, so the mail server must allow it |
| `Email:ContactAddress` | Gets the contact messages |
| `Email:WriteToLog` | `true` writes emails to the log instead of sending them. Only for your own computer |
| `ExamFiles:Path` | Folder with the Excel files to load at startup. Empty: use the exams in the database |
| `Cloudinary:*` | Account for image uploads |
| `DataProtection:KeysPath` | Folder for the keys that protect sign-in cookies. A relative path starts at the folder of the app |
| `Site:Url` | Public address, such as `https://example.com`, for the links in emails, the sitemap, canonical addresses and link previews |
| `Site:Owner` | Who the privacy page names as responsible for the personal data |
| `RateLimiting:FormPostsPerMinute` | Contact, password and email posts allowed per address and page. Default 10 |
| `RateLimiting:ClassFormPostsPerMinute` | The same for sign-in, registration and confirming an email, which a whole class does at once from one address. Default 100 |
| `OpenExams:Limit` | Exams that can be open at once. Others are asked to try later. Empty: as many as fit in the memory of the app |

### Secrets

Keep keys and passwords out of `appsettings.json`, because it is in git. During development use
`dotnet user-secrets set "Email:Password" "<password>" --project src/OnlineExamer.Web`, which saves them outside the repository.
In Docker put them in `.env`, which git ignores.
