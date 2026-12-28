---
slug: go-live
title: Go-live checklist
order: 11
chapter: Getting started
summary: See what is left to do before the system is used for patients.
routes:
  - /admin/setup
---

The system checks what it can see, such as whether a backup exists or a demonstration account is still on. You record the rest.

1. Open a step to go to its page.
2. When a step the system cannot see is finished, choose **Mark done**. Add a note that says where the record is.
3. If a step does not apply, choose **Not needed** and say why.

**Undo** removes your answer. The checklist is a reminder. It does not replace your own validation, and a full list is not proof that the system is ready.

## Training copies

Run practice on a separate copy with its own database. On that copy, set `Training:Enabled` to `true` in the settings of the API. A banner then marks every page as training, and the demonstration accounts work.

On any other copy that is not a development one, the password `demo` is refused, even for an account that still has it.
