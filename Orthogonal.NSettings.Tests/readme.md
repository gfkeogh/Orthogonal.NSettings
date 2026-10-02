# Test Notes

Overall, the tests were not created with discipline and grew slowly over time. The following are some of the issues that I have noticed:

- This test project targets net10.0 but the library targets netstandard2.0 and net8.0. I don't know how to make the tests cover both library targets.
- The tests are not safe to run in parallel.
- Tests of the Azure library and the legacy library need clean environments before the tests are run, and that may not be guaranteed at the moment without manual intervention.
