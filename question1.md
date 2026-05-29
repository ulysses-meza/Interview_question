# Edit Allocation Page

An allocation is a chunk of time a foreman logs against a job (e.g. "8 hours, cost code 100, billable"). This page lets them edit one existing allocation.

**Fields:** Hours, Cost Code, Memo, Billable.

**Buttons:**

- **Save** — validates and persists changes.
- **Duplicate** — creates a copy of this allocation on the same timecard.
- **Delete** — removes the allocation.
- **Cancel** — closes the page.

Data is loaded from the app's shared local database (EF Core).

---

## QA Report

> A user opens an allocation showing `8` hours, types `8.5` over it, taps **Duplicate**, then taps **Cancel**. When they re-open the allocation, it shows `8.5`.

Walk us through what's happening, and flag anything else on the page that concerns you.
