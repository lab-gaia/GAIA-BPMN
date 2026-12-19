CREATE TABLE login_attempts (
    "Id" uuid PRIMARY KEY,
    "OccurredAt" timestamptz NOT NULL,
    "Ip" varchar(45),
    "Username" varchar(100) NOT NULL,
    "Success" boolean NOT NULL,
    "HttpStatus" integer
);
CREATE INDEX "IX_login_attempts_Username_OccurredAt" ON login_attempts ("Username", "OccurredAt");
CREATE INDEX "IX_login_attempts_Ip_OccurredAt" ON login_attempts ("Ip", "OccurredAt");

CREATE TABLE blocked_ips (
    "Id" uuid PRIMARY KEY,
    "Ip" varchar(45) NOT NULL,
    "Source" varchar(16) NOT NULL,
    "HitCount" integer NOT NULL,
    "FirstSeenAt" timestamptz NOT NULL,
    "LastSeenAt" timestamptz NOT NULL,
    "LastUri" varchar(512) NOT NULL,
    "LastUserAgent" varchar(512) NOT NULL
);
CREATE UNIQUE INDEX "IX_blocked_ips_Ip" ON blocked_ips ("Ip");
CREATE INDEX "IX_blocked_ips_LastSeenAt" ON blocked_ips ("LastSeenAt");
CREATE INDEX "IX_blocked_ips_HitCount" ON blocked_ips ("HitCount");
