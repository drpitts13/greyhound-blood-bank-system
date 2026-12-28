---
slug: charge-rules
title: Charge rules
order: 320
chapter: Rules and safety
summary: Map result verification and unit issue events to charge codes, optionally limited to one test or product.
routes:
  - /admin/charge-rules
---

![Charge rules](figures/admin-charge-rules.png)

**Charge Rules** map a clinical event to a charge code. The event is a verified result, a unit issued or transfused, a completed action, or a procedure. An optional key limits the rule to one test code, product code, or action code. A rule with no key matches every event of that type.

A charge rule is the fallback. It is used only when [Test and service billing](test-service-billing), [Product billing](product-billing), or [Action billing](action-billing) has no active entry for the event, so a rule and one of those maps never both charge. Prefer those three screens, and use a charge rule for what they do not cover (for example, every unit issued whose product has no Product billing entry).

Two charge rules for the same event both charge: a rule with no key and a rule keyed to that test or product each add one. Read the queue after a test event and confirm you captured one charge, not two.

Deactivate a rule rather than deleting it once it has captured charges. The captured rows keep the code they were given.
