---
slug: find-units
title: Find units
order: 192
chapter: Inventory
summary: Search available units by antigen typing and product attribute, or list compatible units for a patient.
routes:
  - /inventory/find
---

Tick the antigens the unit must be negative for and the attributes it must have, such as irradiated. Choose **Find units**.

A unit that is positive for a ticked antigen never appears. A unit nobody has typed is left out unless you ask to see it, so you can pick units to test.

## For a patient

Add an MRN and choose a component or a product to check each unit against the patient. Units that are not compatible, or that do not meet a requirement on the chart, are left out and counted by reason. The rest are in this order:

1. units with no caution before units with one
2. the patient's own ABO/Rh before other compatible types
3. the earliest expiry first

Each row says why it is there. There is no score.

> The list reserves nothing. Every check runs again when you allocate and when you issue.
