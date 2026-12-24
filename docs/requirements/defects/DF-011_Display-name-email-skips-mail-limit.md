# DF-011: An email written with a name in front slips past the mail limit

| Field | Value |
|---|---|
| Status | Open |
| Severity | Minor |
| Found in | EP-Paid-Plans/ST-01 and ST-09 |
| Found in build | 0.6.0 (release review, from the code) |
| Fixed in build | pending UAT |
| Found by | Claude (0.6.0 release review) |
| Golden case that should have caught it | none: account behaviour, covered by tests (see Fix notes) |
| Card fields | Back end · Sonnet · Size XS · Release 0.7.0 · Depends on: none |

## Steps to reproduce
1. Save a build with the email `a1<name@example.com>`.
2. Save again with `a2<name@example.com>`, then `a3<name@example.com>`, and so on.

## Expected
The address is refused as not an email address. The limit on mail to one person can't be reset by writing the address differently.

## Actual
`People.NormalizeEmail` accepts it, so each spelling is a new person with its own limit. The mail sender reads the same text as a display name plus an address and delivers every one to `name@example.com`. Only the per-visitor limit still applies.

## Fix notes

### Requirements
1. `People.NormalizeEmail` returns null unless the text is exactly the address the mail library reads from it (the check the support form already makes: `MailAddress.TryCreate` and `Address` equal to the text). Fix it there, so every caller gets it.
2. Each caller keeps its own answer for a bad address: save build asks for an email, "Get my plans back" answers 202 and sends nothing.
3. No migration. People already saved under such an address are left as they are.

### Tests
1. **DF011_AC1** `a1<name@example.com>`, `<name@example.com>` and `"A" <name@example.com>` are refused; saving a build with one answers 400, creates no person and sends nothing.
2. **DF011_AC2** Plain addresses are still accepted and lowercased, including `first.last+tag@example.co.uk` and `o'brien@example.com`.

### What was built
`People.NormalizeEmail` now also needs `MailAddress.TryCreate` to succeed with `Address` equal to the trimmed, lowercased text. Every caller gets it and keeps its own answer. No migration. Tests: `DF011_AC1_*` (`PaidLockDatabaseTests`, `SavedBuildTests`), `DF011_AC2_*` (`PaidLockDatabaseTests`).

Added in review: a quoted name (`"name"@example.com`), a dot at the end, and a domain the mail sender rewrites (wide letters, a hidden hyphen) are refused too, because they reach the same mailbox and reset the limit the same way. Real non-English domains are still accepted.

Known limits: a non-English domain and its `xn--` form still count as two people. An address the mail library can't read, such as `first..last@example.com`, is now refused everywhere, the payment webhook included: if Stripe ever sent one, the webhook would answer 500 and the purchase would not be recorded (not checked whether Stripe accepts such an address).
