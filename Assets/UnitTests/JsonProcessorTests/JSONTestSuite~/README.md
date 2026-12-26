# JSONTestSuite

The `test_parsing` files of [JSONTestSuite](https://github.com/nst/JSONTestSuite) by Nicolas Seriot, MIT licensed (see `LICENSE`).
Copied from commit `1ef36fa01286573e846ac449e8683f8833c5b26a`.

`JsonTestSuiteTest` runs every file:

- `y_` files are valid JSON and must be read.
- `n_` files are invalid JSON and must be rejected with a `JsonException`.
- `i_` files are left to the parser: they must be either read or rejected with a `JsonException`, never fail otherwise.

This folder ends with `~`, so Unity doesn't import it.
