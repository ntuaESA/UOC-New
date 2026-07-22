# Required security remediation

The legacy history contains database and Active Directory credentials. Treat them as compromised even though the repository is private.

1. Rotate every exposed SQL login and the Active Directory service account.
2. Replace tracked connection strings with deployment-time secrets.
3. Purge old values from Git history after rotation.
4. Review repository access and audit recent use of the exposed accounts.
5. Define Windows groups for read, editor, and administrator policies before enabling modern write workflows.
6. Keep production errors generic and disable debug compilation.

The modern application contains no functional default connection string and requires authenticated users by default.

