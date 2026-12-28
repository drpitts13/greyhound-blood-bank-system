---
slug: access-keys
title: Access keys
order: 22
chapter: Directory and audit
summary: Give a screen or system access to one part of this system, and revoke it.
routes:
  - /admin/access-keys
---

A key works without a person signing in and opens one thing only: the [lab wall display](wall-display), incoming HL7 messages, incoming instrument results, or the status check for a monitoring tool. The status check names no patient, unit, or person.

A key for another system must have a last day, one year away at most. An alert shows two weeks before it ends.

1. Choose **Create a key**. Name what will use it, what it opens, and its last day.
2. Copy the key. It shows once, and only a scrambled form is stored. If you lose it, create another.

The list shows when each key was last used, to the nearest hour. **Revoke** a key when its screen is retired or it may have been copied. It stops working at once.

## Replace a key

1. Choose **Replace** and set the last day of the new key.
2. Set how many days the old key keeps working, so the other system can be changed without a gap.
3. Copy the new key and give it to the other system.

Send a key only over HTTPS, in the header `X-Access-Key`.
