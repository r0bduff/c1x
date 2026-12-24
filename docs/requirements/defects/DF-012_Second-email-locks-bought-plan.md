# DF-012: Confirming a second email on a device locks the plan bought with the first

| Field | Value |
|---|---|
| Status | Open |
| Severity | Major |
| Found in | EP-Paid-Plans/ST-07 and ST-09 |
| Found in build | 0.6.0 (release review, from the code) |
| Fixed in build | pending UAT |
| Found by | Claude (0.6.0 release review) |
| Golden case that should have caught it | none: account behaviour, covered by tests (see Fix notes) |
| Card fields | Back end · Opus · Size S · Release 0.7.0 · Depends on: DF-010 |

## Steps to reproduce
1. Buy a plan with email A. On a second device, open the emailed purchase link and confirm with A. The plan is open.
2. On that device, save a build of the free plan with email B.
3. Open the link in B's email and confirm with B.
4. Open the bought plan.

## Expected
The plan is still open on this device.

## Actual
It is locked, with the Buy button back, until the purchase link is opened and confirmed again. `Links.ConfirmAsync` moves the device from person A to person B, and this device's access came only from being joined to A. The device that paid is not affected (it holds its own grant, PA-D25).

## Fix notes

### Requirements
1. **A bought plan stays open on a device that has opened it** (PA-D32). When a confirmed link moves a device from one person to another, the device first keeps the earlier person's unrefunded purchases as its own grants (`device_purchases`, as a paid device has), in the same transaction.
2. Nothing else carries over: the device is joined to the new person, and sees the earlier person's saved builds only if it saved them itself (PA-D18).
3. A refund or deleting the person still ends the access.
4. A wrong email on a link changes nothing.

### Tests
1. **DF012_AC1** Given a device opened by A's purchase link, when it confirms B's build link, then A's plan is still owned there and B's build opens.
2. **DF012_AC2** Then A's purchase is refunded, or A is deleted: the plan locks on that device.
3. **DF012_AC3** A device that never confirmed A's email gets nothing of A's, and A's other saved builds don't show on the moved device.

### What was built
`Links.ConfirmAsync` copies the earlier person's open purchases (not refunded, and not a slow payment that failed, PA-D28) into `device_purchases` before it moves the device, in the same transaction. Refunds and deleting a person already covered those grants. No migration. A device that moved before this fix gets nothing back by itself: opening the purchase link again does it.

Tests, all in `UnlockLinkTests`: `DF012_AC1_*`, `DF012_AC2_*` (refund, and delete), `DF012_AC3_*`. `ST07_AC4_*` expected the first plan to be gone after the move; it now expects both.

Added in review: when both people bought the same plan, the device's own person's purchase is used first, so a save or a PDF email goes to them and not the earlier person. Test: `DF012_WhenBothPeopleBoughtThePlan…` in `SavedBuildTests`.
