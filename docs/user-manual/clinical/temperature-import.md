---
slug: temperature-import
title: Read a temperature file
order: 251
chapter: Inventory
summary: Read in a file from your temperature monitoring system.
routes:
  - /storage-temps/import
---

1. Export a CSV file from the monitoring system and choose it here.
2. Check the columns, the scale, the order of day and month, and whether times are facility time or UTC. Look at the first and last times and the range to be sure they read correctly.
3. Match each device in the file to a storage location. These choices are remembered.
4. Choose **Save these readings**.

A reading out of range opens a deviation and an alert, as a typed reading does. Readings out of range one after another share one deviation. A reading already on file is skipped, so files may overlap.

> Warning. This does not replace the monitoring system's own alarm. Readings appear here only when someone reads in a file.
