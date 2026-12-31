---
slug: signing-in
title: Signing in
order: 20
chapter: Getting started
summary: Sign in with your username, password, and workstation. Sessions expire, and five failed attempts lock the sign-in.
routes:
  - /login
---

![Sign in](figures/signing-in.png)

Open the application. If you are not signed in, the sign-in screen asks for three things.

1. **Username.** This is the account your administrator created. It is not your display name.
2. **Password.**
3. **Workstation.** This is recorded on the audit trail with your actions. The field starts as the computer name. Change it when you are working at a different bench or when your procedure names the workstation.

Choose **Sign in**. A wrong password or an unknown account shows an error and does not open a session. After five failed attempts the account is locked until an administrator unlocks it.

If you have set up an authenticator app, the page then asks for the 6-digit code. A wrong code counts as a failed attempt. If facility policy requires an authenticator for your role and you have not set one up, you cannot sign in until you do: the page shows a key to add to your authenticator app, and the first code from the app completes setup and signs you in.

## After you sign in

The sidebar shows only the areas your permissions allow. The dashboard lists those permission codes under **Your access**. A role change does not apply to a session that is already open. Sign out and sign in again after an administrator changes your roles.

**Preferences**, under your name at the bottom of the sidebar, sets the text size, the theme, and other choices for your account.

## How long a session lasts

The session ends after 30 minutes without activity, and it ends 12 hours after sign-in even if you are still working. Signing out, an administrator lock, or deactivating the account also ends it. When the session ends, the next action returns you to the sign-in screen. Finish or save the work you are in before you leave the bench.

Reloading the page, or opening HemoCore in a second tab of the same browser, keeps you signed in. The time limits still apply. If the screen was locked, it opens locked and shows no record until you enter your password. Signing out in one tab signs out the others. Closing the browser ends it, unless the browser is set to reopen where it left off; then the time limits decide.

> Warning. Do not share a signed-in session. The audit trail records the signed-in user as the person who performed the action.

## Training database

A training or development database may show demo accounts on the sign-in screen. Those accounts are described in [Training data](training-data). Do not use a demo password on a clinical system.

## A temporary password

When an administrator gives you a temporary password, sign in with it. The page then asks for a new one, twice. You are signed in once the new password is accepted, and the temporary one stops working.

## Lock the screen

Choose **Lock** at the top of the page when you step away. The page is covered, and unsaved work stays under it. Enter your password or PIN to go on. A wrong password counts as a failed attempt.

Another person can choose **Sign in as someone else**. Your unsaved work is then lost. Your facility can have screens lock by themselves after some minutes without activity.
