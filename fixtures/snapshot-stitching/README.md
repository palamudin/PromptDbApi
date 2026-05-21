# Snapshot Stitching Fixture Pack

These synthetic CSVs model two ages of the same exported business data.

Expected continuity:

- `CUST-1001`, `CUST-1002`, and `CUST-1003` survive from March to April.
- `CUST-1001` changes email and segment, which should be detected as an attribute drift.
- `CUST-1004` disappears after March.
- `CUST-1005` appears in April.
- `TCK-3002` survives across ticket snapshots and moves from `open` to `closed`.

These examples are meant to drive timeline ordering and later stitch detection.
