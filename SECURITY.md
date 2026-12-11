# Security policy

Please report vulnerabilities confidentially through
[GitHub Security Advisories](https://github.com/trosinde/AzDO-mcp/security/advisories/new)
(“Report a vulnerability”). Please do not open a public issue.

Do not copy real PATs, server URLs or customer data into the report; placeholders are enough.

You will get an answer as soon as the maintainer has reviewed the report.

## Release signing

Regular releases (tags without `-`) are signed with the code signing certificate of AzDO MCP Manager. Its public
part is committed as `build/signing/AzdoMcp.cer`.

- SHA-1 thumbprint: AAEA1A87A2BB82C33D1B70AD73EA946C65179C4F
- Valid until: 2029-12-05
