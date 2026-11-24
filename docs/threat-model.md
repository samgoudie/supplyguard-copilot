# Threat model and assurance scope

This is a design record, not a penetration-test certificate. Verify implementations against the current tests and deployment report.

## Assets and boundaries

- User identity, case evidence, stock facts, proposal versions, approvals, runtime configuration and model credentials.
- Browser -> authenticated backend -> workflow -> model/read-only tools -> transactional ledger and evidence storage.
- Supplier content and model output are untrusted. They are data, not authorisation.
- Development Replay is a separate trust boundary from Azure Live.

| Threat | Required control | Evidence to inspect |
|---|---|---|
| Spoofed user or role | Validate tenant and allowed object ID at backend, no browser role selector; enforce authentication at hosting boundary | API authentication middleware and denied-access runtime tests |
| CSRF | JSON-only mutations, custom request header and same-origin enforcement; no permissive cross-origin credentials | Mutation request guard |
| Prompt injection in source evidence | Allowlisted read-only tools, strict bounded schema, domain validation, no arbitrary URL or executor access | Tool-loop tests and observed trace |
| Invented supplier availability | Candidate IDs must resolve to the captured source; compatibility/freshness remain code checks | Candidate validation tests |
| Approval tampering/staleness | Current version/hash/evidence checks, reassessment after reopening and optimistic concurrency | Approval denial fixtures |
| Duplicate workflow/execution | Stable operation IDs, outbox reconciliation and persisted idempotent receipt | Replay/concurrency tests |
| Excess inference spend | Maximum rounds, output tokens, retries and timeout, explicit exhaustion | Budget tests and runtime settings |
| Data loss on restart | SQL ledger in Azure; local file Replay visibly non-production | Store adapter and restart tests |
| Secret leakage | Managed identity, no browser secrets or committed CLI cache; redacted logs | Ignored paths and staged-content audit |
| Public storage/database access | Service-specific network and identity restrictions; no unrestricted SQL AllowAzureServices rule | Actual deployed configuration, not diagram |

## Explicit residual risks

The demo owner can act as all reviewer roles; this is not production separation of duties. Shared Function compute is not a hard isolation boundary between model activities and deterministic modules. Model/schema checks do not establish clinical validity. Hashes identify content but do not make a document trustworthy or independently immutable.

Azure deployments must verify private/restricted connectivity, platform authentication, identity grants and rollback. No successful cloud security control is claimed solely because source/configuration exists.

## References

- [App Service authentication](https://learn.microsoft.com/en-us/azure/app-service/overview-authentication-authorization)
- [Managed identities](https://learn.microsoft.com/en-us/entra/identity/managed-identities-azure-resources/overview)
- [Prompt-injection considerations](https://learn.microsoft.com/en-us/azure/ai-services/openai/concepts/content-filter-prompt-shields)
