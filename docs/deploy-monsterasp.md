# Put the site on MonsterASP.NET

[MonsterASP.NET](https://www.monsterasp.net/) is shared hosting for .NET with PostgreSQL. There is no server to look after and no
Docker. GitHub builds the site and uploads it. For your own server see [deploy.md](deploy.md).

| | Free plan | Premium |
| --- | --- | --- |
| Good for | A trial with made-up accounts. The terms forbid real sites with personal data | Real students |
| Address | `something.runasp.net` | The same, or your own domain |
| Memory | 256 MB, about 10 open exams | 512 MB, about 120 open exams. More can be bought |
| Emails | Through another provider, such as Gmail | The same, or through their server when you have a domain |
| Backups | None | Daily, kept for 14 days |

Do the steps in order.

## 1. Create the website and the database

In the control panel create a website and a **PostgreSQL** database, and allow remote access to the database.

## 2. Write the settings

Open the website, then **Scripting** and **Environment variables**, and add these:

| Name | Value |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | The connection string of the database, with `;Maximum Pool Size=20;No Reset On Close=true` at the end |
| `Admin__Email`, `Admin__Password` | The first admin. The user name is `admin`. Choose a long new password |
| `Site__Url` | The address of the site, such as `https://something.runasp.net` |
| `Site__Owner` | The person or company that the privacy page names |
| `DataProtection__KeysPath` | `../private/keys`. Without it everyone is signed out after each update |
| `OpenExams__Limit` | `10` on the free plan, `120` with 512 MB. It must be set, because the app can't see the memory of the plan |
| `Email__Host`, `Email__UserName`, `Email__Password` | The mail server |
| `Email__SenderAddress` | The address that all mail comes from |
| `Email__ContactAddress` | Where the contact messages go |

With Gmail, the host is `smtp.gmail.com`, the user name and the sender are your Gmail address, and the password is an
[app password](https://support.google.com/accounts/answer/185833), not the one of your account.

Nobody can register without working emails. The admin can sign in without them.

## 3. Let GitHub upload the site

Open the website, then **Deploy**, and turn on **WebDeploy**. Copy its four values into the
[secrets of the repository](https://github.com/NickolayNanov/Examer/settings/secrets/actions):

| Secret | Value in the control panel |
| --- | --- |
| `SERVER_COMPUTER_NAME` | Server |
| `WEBSITE_NAME` | Site |
| `SERVER_USERNAME` | Login |
| `SERVER_PASSWORD` | Password |

Then open [Hosting](https://github.com/NickolayNanov/Examer/actions/workflows/hosting.yml), press **Run workflow** and choose the
memory of the plan. Do the same for every update. The Excel and PDF files are never uploaded.

Now open the site. The first visit starts it, creates the tables and the admin, and shows the home page without exams.

On the free plan HTTPS is off until you [ask their support](https://help.monsterasp.net/domains-https/https/lets-encrypt) for it.
Until then use `http://` in `Site__Url` too, and don't sign in with a password that you use anywhere else.

## 4. Load the exams once

The exams live in the database. When the home page of the site has opened at least once, run this on your own computer with Docker
running:

```sh
deploy/load-exams-to.sh
```

It asks for the connection string from step 2, with the address for **remote** access. Run it again when the files change.

## 5. Check the site

Sign in as `admin`, open an exam, mark an answer and reload the page. The answer must still be there. Then remove
`Admin__Password` from the environment variables, because only the first start needs it.

## Problems

| What you see | What to check |
| --- | --- |
| "The site has no accounts yet" in `load-exams-to.sh` | Open the site once, so that it creates the admin |
| HTTP Error 500.30 | The app did not start. Most often the connection string or `Admin__Email` and `Admin__Password` are missing |
| "В момента няма свободни места" | `OpenExams__Limit` is reached. Buy more memory, run the workflow with the new size and raise the limit |
| No emails | The host, the user name or the password of the mail server, or a sender address that it does not allow |
| Slow first page | The site stops after 30 minutes without visitors on the free plan and after 3 hours on Premium |
