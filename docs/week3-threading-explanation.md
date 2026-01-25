# Week 3 - Threading, Logs, and Summary Tests

This document explains the summary-length tests, extraction logs, and
why using threading improves overall processing time.

## Summary length tests

The summary limiter is tested with simple unit tests in
`tests/AudioProcessor.Tests/SummaryTrimmerTests.cs`.

Coverage:

- Empty input (null, empty string, whitespace) returns an empty summary.
- A summary shorter than 50 characters is returned trimmed.
- A summary longer than 50 characters is truncated to 50 characters.

These tests are fast and do not call the AssemblyAI API. They validate
the 50-character rule locally and deterministically.

## Logs for extraction time

The summary extraction pipeline logs the elapsed time in
`UseCases/ExtractAudioSummary.cs`. The log message includes the total
milliseconds spent calling AssemblyAI and waiting for completion. This
helps track performance regressions and verify that threading changes
reduce total processing time.

## Threading explanation

The upload flow runs two I/O-heavy operations in parallel:

1. Uploading the compressed audio to the file store.
2. Uploading the audio to AssemblyAI and polling for the summary.

Both tasks are network bound. By running them as separate tasks and
awaiting `Task.WhenAll`, the runtime does not block a single thread
waiting for both operations to finish in sequence. Instead, it overlaps
their wait time. This reduces overall latency from roughly
`upload + summary` to about `max(upload, summary)`, which is the best
possible outcome when both operations are independent.

This approach also keeps CPU usage low because the threads are released
back to the thread pool during network waits. The main request completes
as soon as both operations finish, and the user sees the summary without
adding extra blocking time to the file upload.
