---
slug: scheduled-reports
title: Scheduled reports
order: 321
chapter: Interfaces and reports
summary: Have a report run by itself and open its files.
routes:
  - /reports/stored
---

A person who can design reports adds a schedule: which report, PDF, Excel, or CSV, and how often. Times are on the facility clock.

**Days to cover** fills in the date range when the report asks for one. Other questions keep the report's own starting value. **Files to keep** is how many are held before the oldest is deleted.

Anyone who can run reports can open the files. Each opening is written to the audit trail.

If the system was off at the scheduled time, the report runs once when it is back. A report that fails shows why, raises an alert, and tries again at its next time.

> Files stay in the app. Nothing is emailed or sent.
