DROP INDEX IF EXISTS "IX_processes_ExternalKey";
CREATE INDEX IF NOT EXISTS "IX_processes_ExternalKey" ON processes ("ExternalKey");
CREATE INDEX IF NOT EXISTS "IX_processes_FileName" ON processes ("FileName");
