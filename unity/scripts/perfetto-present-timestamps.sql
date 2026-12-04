-- AI-025 / AI-024 1.4 "Frame": presented app-layer buffers, one present timestamp (ns, BOOTTIME) per row.
-- Dropped frames are excluded as rows, so the next interval grows by the dropped period (not discarded).
-- Usage: trace_processor_shell -q unity/scripts/perfetto-present-timestamps.sql trace.pftrace --query-file ...
-- Replace PACKAGE with the package id. UNVERIFIED against a real Pixel 3 trace: AI-024 section 4 requires the
-- Architect to confirm the column semantics on the first trace before any pass is recorded.
SELECT a.ts + a.dur AS present_ts
FROM actual_frame_timeline_slice a
JOIN process p USING (upid)
WHERE p.name = 'PACKAGE' AND a.present_type != 'Dropped Frame'
ORDER BY present_ts;
-- Feed the column to the analysis script, one number per line:  --source device --frames presents.txt --period-ms 16.667
