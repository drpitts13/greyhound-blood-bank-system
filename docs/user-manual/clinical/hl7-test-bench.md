---
slug: hl7-test-bench
title: Try an HL7 message
order: 345
chapter: Interfaces and reports
summary: See what a message would do, without saving anything.
routes:
  - /hl7/test
---

Use this page when you set up a connection, or to find out why a message fails.

## Try a message

1. Open **HL7**, then **Try a message without saving it**.
2. Choose the connection, so its field map and translations are used.
3. Paste the message. Use a made-up patient where you can.
4. Choose **Try it**. **Use a sample** fills in an example.

The page shows:

- the answer the sending system would get,
- each field that was read, where it was looked for, and what was found,
- every record that would be added or changed.

Nothing is kept. No order, patient, or message is saved, and no reply is sent.

A result depends on what is on file now. An update for an unknown patient fails here as it would in real use.

You need the right to manage HL7.
