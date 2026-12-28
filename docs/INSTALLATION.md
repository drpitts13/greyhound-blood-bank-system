# Install and update

For the person who looks after the server. Try both on a training copy before the live system.

> The software does not certify anything. Your facility validates each version for its own use before patients depend on it. REQUIRES REGULATORY / SME VERIFICATION.

## What you need

- Windows Server 2019 or later, 64-bit, and an account that is an administrator on it.
- SQL Server 2019 or later, on this server or another. The person who installs needs the `sysadmin` role for the installation, or `dbcreator` and `securityadmin`.
- A certificate for the name people type in the browser, with its private key, in the computer's Personal store.
- Room for three copies of the database. An update uses a backup and a test copy.
- The package, `BloodBankLIS-<version>.zip`. Compare its SHA-256 with the one you were given, then unpack it.

## Install

In PowerShell as an administrator, in the unpacked folder:

```powershell
.\Install-BloodBank.ps1 -SqlServer "localhost" -TrustDatabaseCertificate -Admin jdoe -AdminName "J Doe" -HostName bloodbank.example.org -CertificateThumbprint "0123..."
```

Leave out `-TrustDatabaseCertificate` when SQL Server is on another computer. That server then needs a certificate this one trusts.

The script:

1. checks that every file is the one that was packaged,
2. creates the database with roles, policies, and example tests, products, and rules,
3. creates your administrator account and shows a password that works once,
4. sets up two Windows services, **Blood Bank LIS server** and **Blood Bank LIS site**, that start with Windows,
5. gives each service only the rights it needs, and waits until the server answers.

There are no patients, units, or demonstration accounts. Sign in, choose your password, and follow **Administration**, **Go-live Checklist**. The example tests, products, and rules must be reviewed by your medical director.

| Folder | What is in it |
|---|---|
| `C:\BloodBankLIS\versions` | One folder for each version. The services run the newest. |
| `C:\BloodBankLIS\settings` | `api.json` and `web.json`. Updates do not change them. |
| `C:\BloodBankLIS\keys` | Keys that protect authenticator codes. Back them up apart from the database. |
| `C:\BloodBankLIS\backups` | Database backups. Copy them to another place. |

After you change a settings file, restart both services.

### Other choices

- `-Training` makes a copy to practice on, with a banner on every page and demonstration accounts. Give it its own server and database.
- `-ApiSecurePort 5443` lets other systems send HL7 messages or instrument results over HTTPS with an access key.
- `-BackupFolder` is a folder on the database server. The database service must be able to write to it.
- `-DatabaseLogin` names the account when SQL Server is on another computer. Use the computer's own account, `DOMAIN\SERVER$`.

### Database rights

The API's account gets `db_datareader`, `db_datawriter`, and `db_backupoperator` in the database, and `dbcreator` on the server. It needs the last one to verify backups and to restore test copies. It cannot change the structure of the database. That is done only by the person who installs or updates.

### Certificate

The services must be able to read the private key. If the script could not arrange it: open **Manage computer certificates**, right-click the certificate, choose **All Tasks**, **Manage Private Keys**, and give **Read** to `NT SERVICE\BloodBankLIS-Web` and `NT SERVICE\BloodBankLIS-Api`. When you renew the certificate with the same name, do this again and restart the services.

## Update

### Days before

Unpack the new package on the server and run:

```powershell
.\Update-BloodBank.ps1 -CheckOnly
```

People can go on working. The script backs up the live database, restores the backup under another name, updates that copy, and compares every table and the audit trail with what was there before. Then it removes the copy. The time this takes is about how long the update will take.

Read what changed, and do your own validation of the new version on a training copy.

### On the day

1. Tell people, and start your downtime procedure. Print the downtime packet.
2. Run `.\Update-BloodBank.ps1`.
3. It stops the application, repeats the check on a new backup, updates the live database, and starts the new version.
4. Do the checks your procedure asks for, such as opening a chart, printing a label, and sending a test message.
5. End the downtime.

If the check does not pass, the live database is not touched and the old version starts again.

The new version does not start on a database that was not updated, and an old version does not start on one that was.

An update adds what the program itself needs, such as new permissions and reports. It never adds or changes your tests, products, rules, or policies.

## Go back to the version before

A database that was updated cannot be taken back a step. You restore the backup the update made. Work entered since then is lost from the system, so go back only before people start to use the new version, or enter that work again from the downtime forms.

1. Stop **Blood Bank LIS site** and **Blood Bank LIS server**.
2. In SQL Server Management Studio, restore the file `...-before-update-....bak` over the database.
3. Point each service at the folder of the version before. For version 1.0.0, in PowerShell as an administrator:

```powershell
Set-ItemProperty HKLM:\SYSTEM\CurrentControlSet\Services\BloodBankLIS-Api -Name ImagePath -Value '"C:\BloodBankLIS\versions\1.0.0\api\BloodBankLIS.Api.exe"'
Set-ItemProperty HKLM:\SYSTEM\CurrentControlSet\Services\BloodBankLIS-Web -Name ImagePath -Value '"C:\BloodBankLIS\versions\1.0.0\web\BloodBankLIS.Web.exe"'
```

4. Start both services, sign in, and check the last entries in the audit trail.

## Watch the system

`/health/live` and `/health/ready` on the site answer without a sign-in. `/api/status` on the server gives the version, the last backup, and open alerts to a monitoring tool that has an access key for it.

## Build a package

On a development computer with the .NET 10 SDK:

```powershell
.\scripts\package\New-Package.ps1 -Version 1.0.0
```

The package appears in `artifacts`.
