# Prompt: review a pull request

```
Review this diff against the spec linked in the PR, then against docs/ai/review-checklist.md.
The spec wins if the diff is stylish but wrong.

Look specifically for:
- behavior the spec asked for that is missing
- a new public method or package that does not exist, or that the spec did not ask for
- an endpoint without a policy
- SQL concatenated from a request value
- a query inside a loop
- .Result or .Wait()
- a catch that swallows and returns an empty success
- a secret or a real customer name
- a test that arranges a fake and asserts the fake
- a DbContext registered as anything but scoped, or a scoped service injected into a singleton
- 401 vs 403 vs 400 vs 409 used incorrectly

Write the review as: finding, file, why it fails the spec or the checklist, and the direction of the fix.
Do not rewrite the feature. Do not merge.
```
