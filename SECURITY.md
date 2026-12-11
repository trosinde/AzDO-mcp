# Security policy

Please report vulnerabilities confidentially through
[GitHub Security Advisories](https://github.com/trosinde/AzDO-mcp/security/advisories/new)
(“Report a vulnerability”). Please do not open a public issue.

Do not copy real PATs, server URLs or customer data into the report; placeholders are enough.

You will get an answer as soon as the maintainer has reviewed the report.

## Release signing

Regular releases (tags without `-`) are signed with the code signing certificate of AzDO MCP Manager. Its public
part will be committed as `build/signing/AzdoMcp.cer`.

- SHA-1 thumbprint: pending (extracted from the signed v2.6.0 release, see `/setup-repository`)
