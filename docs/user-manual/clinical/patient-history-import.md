---
slug: patient-history-import
title: Importing patient history
order: 54
chapter: Patients and orders
summary: Bring blood types, antibodies, and special requirements from an earlier system into charts, one reviewed row at a time.
routes:
  - /patients/history-import
---

Open **Patients** and choose **Import history**. You need permission to record blood types and antibodies by hand.

## Prepare the file

Save a CSV file with these headings, in this order: MRN, LastName, FirstName, DateOfBirth, Sex, ABORh, Antibodies, Requirements, Comment. Dates are yyyy-MM-dd. Separate several antibodies or requirements with semicolons. A file with wrong headings or a short row is refused whole.

## Review the rows

Uploaded rows wait under **Pending**. **Fix** marks a problem that stops a row, such as an MRN that belongs to someone else here. **Note** marks something to read first, such as an antibody that is not in the catalog. Select rows and choose **Accept into charts**, or give a reason and reject them.

By default, someone other than the person who uploaded the file must accept it. Your facility can change this in Facility Policy.

## What accepting does

- A new MRN registers the patient. A known MRN must match the name and date of birth.
- The blood type is added as an earlier record. It never becomes the current type.
- An earlier type that matches the current tested type counts as the second type on file, as any historical type does.
- Antibodies are added as historical. They still count for antigen-negative units and crossmatch rules.

> An antibody that is not in the catalog is kept as text only. Units are not checked for that antigen. Add the antibody to the catalog, then record it on the chart.
