---
slug: order-cancellation-reasons
title: Order cancellation reasons
order: 180
chapter: Catalog
summary: Define the reasons a user must pick when cancelling an order.
routes:
  - /admin/order-cancellation-reasons
---

![Order cancellation reasons](figures/admin-order-cancellation-reasons.png)

**Order Cancellation Reasons** is the list the order screen requires. Cancellation cannot be saved without a code. Add a reason for each situation your procedure distinguishes, such as duplicate order, patient discharged, or collected on the wrong patient. The code and the explanation are both stored on the order.

Do not add a single reason called "Other" and expect the bench to explain in a comment if your procedure needs the reason to be reportable. The code is what reports and the audit trail group on.

The reason with code **SPEC-EXPIRED** is the one the system uses when it cancels the orders of an expired specimen by itself; the page says so under it. You can change its text, and the system cancellations use the new text. Keep the code: if it is changed or the reason is inactivated, the system cancellations use the built-in text "Specimen expired."

Inactivate a reason to stop new cancellations from using it. Orders already cancelled keep the reason they were given.
