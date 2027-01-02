# Put the site online

This runs the site on one Linux server with Docker. HTTPS certificates and daily backups are automatic. Do the steps in order.

**These steps are for a new installation.** They start with an empty PostgreSQL database. Nothing is moved from the old version of
the site, which used SQL Server:

| In the old database | After these steps |
| --- | --- |
| Users, passwords and roles | Not there. Students register again, and the first admin gives others the Admin role |
| Solved exams and results | Not there |
| Exams added or changed by an admin | Not there. Only the exams in `data/exams` are loaded |

If an old installation has data that matters, keep its database and don't switch to this version yet. Moving the data needs a
separate migration, which does not exist.

## Before you start

- A server with at least 2 GB of memory, [Docker](https://docs.docker.com/engine/install/) and open ports 80 and 443.
- A domain whose DNS `A` record points to the server.
- A [SendGrid](https://sendgrid.com) account with a **verified sender** and a new API key that may only send mail. Nobody can
  register without it, because new accounts are confirmed by email. Mail from your own domain
  ([domain authentication](https://www.twilio.com/docs/sendgrid/ui/account-and-settings/how-to-set-up-domain-authentication))
  lands in spam less often than mail from a Gmail address.

## 1. Get the code without the exam files

On the server:

```sh
git clone --filter=blob:none --no-checkout https://github.com/NickolayNanov/Examer.git examer
cd examer
git sparse-checkout set --no-cone '/*' '!/data/' '!/docs/exam-papers/'
git checkout master
```

The image never has the Excel and PDF files, even when they are in the folder. The pictures of the questions are in it, because
the exam pages show them.

## 2. Write the settings

```sh
cp .env.example .env
chmod 600 .env
nano .env
```

Set a long random `POSTGRES_PASSWORD` (`openssl rand -hex 24`) and everything under "On a server". The password can't be changed
here after the first start, because the database keeps the first one.

## 3. Start

```sh
docker compose up --build --detach
```

Open the site at once, sign in as the first admin (see `DatabaseInitializer.cs`) and change the password under **Моят профил**.
The first password is public in the repository.

## 4. Load the exams once

The exams live in the database. Copy the files from your computer, load them, and delete them from the server:

```sh
scp -r data/exams you@server:exams        # on your computer
deploy/load-exams.sh ~/exams              # on the server, in the examer folder
rm -r ~/exams
```

Do the same when the files change. Only new and changed ones are loaded, and the results of the students stay.

## Memory and the number of students

Each open exam takes about 1 MB of memory. When the memory for the app is nearly used, new students see a page that asks them to
try again in a few minutes, and those who already started can go on. Set the memory in `.env` with `WEB_MEMORY` and leave the
rest for the database and the system:

| Server | `WEB_MEMORY` | Exams open at once |
| --- | --- | --- |
| 2 GB | `1400m` (default) | About 840 |
| 4 GB | `3000m` | About 1,800 |

## Update

```sh
git pull
docker compose up --build --detach
```

## Backups

The `backup` container saves the database at every start and then once a day in `backups/`, and keeps the files for 14 days
(`BACKUP_KEEP_DAYS`; the privacy page names 14 days, so change both). `docker compose ps` shows it as unhealthy when the newest
backup is too old.

The files have personal data, so only root can read them. They are on the same server as the database: **copy them to another
place too**, or both can be lost together. From another computer, for example every night:

```sh
rsync --archive --rsync-path='sudo rsync' you@server:examer/backups/ examer-backups/
```

To save one now, for example after loading the exams, run `docker compose restart backup`.

To go back to a backup:

```sh
sudo ls backups
deploy/restore.sh examer-2027-01-31-030000.dump
```

A damaged backup is refused before the site stops. The script then saves the current database next to the others and changes
nothing if the restore fails. Accounts that were deleted after the backup come back, so delete them again. The copies named
`before-restore-…` are also deleted after 14 days.

## Problems

| What you see | What to check |
| --- | --- |
| No HTTPS | `docker compose logs caddy`. The DNS record and ports 80 and 443 must lead to this server |
| No emails | `docker compose logs web`. A refused email has a status from SendGrid: 401 is a wrong key, 403 is a sender that is not verified |
| "Bad Request - Invalid Hostname" | The address in the browser is not `SITE_DOMAIN` |
