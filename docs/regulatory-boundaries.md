# Regulatory boundaries and production gates

This document is engineering scoping, not legal advice or certification. Reference date: 15 October 2026. Confirm the law in force and current official forms before any real pilot.

## Intended purpose

Investigate synthetic medicine supply interruptions using product, stock, supply and aggregate-demand data. Draft nonbinding mitigation and bilingual notices for a human reviewer. All execution receipts are simulated.

Out of scope: patient data, individual eligibility/triage, prescribing, dose conversion, binding rationing, real stock purchase/reservation, import authorisation, statutory reporting and public communications.

| Area | Position / unresolved production gate |
|---|---|
| GDPR | No patient data does not mean no personal data: reviewer identities and contact details remain personal. Establish controller/processor roles, lawful basis, retention, contracts and DPIA screening before production. |
| Norwegian Health Registry Act | Applicability depends on actual purpose and data; do not assume it applies solely because the domain is healthcare. |
| EU AI Act | Healthcare context alone does not establish high-risk classification. Review intended purpose, Annex III and regulated-product routes. Norwegian/EEA commencement requires separate legal verification. |
| Medical-device qualification | Depends on intended purpose. Absence of patient data is not a blanket exemption. Alternative recommendations and clinical guidance require a module-level assessment. |
| Medicine shortage reporting | Identify the actual duty holder and reporting route. DMP national notification and EMA/ESMP obligations are not interchangeable. |
| Foreign packs / imports | A generated recommendation or pharmacist opinion does not replace DMP permission, importer or wholesaler duties. |
| Commercial confidentiality | Stock and pricing can be sensitive without being patient data. Real feeds require partner-specific access and sharing terms. |
| Records | Hashes and exports support traceability, not automatically legal records retention. Obtain retention, redaction and archive requirements from the responsible organisation. |

## Readiness gates not met by synthetic demonstration

- Actual agency sponsorship, data-sharing permissions and authorised partner/test API access.
- Independent clinical/pharmacist validation, approved rules/freshness thresholds and qualified translation.
- Legal intended-purpose/classification assessment and current Norwegian/EEA applicability.
- Verified production network boundaries, security assessment, resilience/recovery objectives and rehearsed operations.
- Separation of duties, clinically competent reviewers and real action enablement.
- Real historical/prospective forecasting performance and actual business value.

## Evidence honesty

Synthetic runs establish code behaviour on declared fixtures, not clinical safety or forecasting generalisation. No interviews or endorsements are claimed. Claims such as tripled shortages, 3-5x import cost and 6-8 weeks earlier detection are unverified hypotheses and must not appear as measured benefits.

## Official references

- [DMP shortage notifications](https://www.dmp.no/en/security-of-supply/medicine-shortages/information-for-marketing-authorisation-holders/notification-of-shortages)
- [DMP foreign-pack permissions](https://www.dmp.no/forsyningssikkerhet/legemiddelmangel/informasjon-for-legemiddelfirma/soknad-om-tillatelse-til-salg-av-utenlandske-pakninger)
- [EMA ESMP scope](https://www.ema.europa.eu/en/human-regulatory-overview/post-authorisation/medicine-shortages-availability-issues/european-shortages-monitoring-platform)
- [DMP software qualification](https://www.dmp.no/medisinsk-utstyr/programvare-som-medisinsk-utstyr/kvalifisering-og-klassifisering-av-programvare)
- [European Commission AI framework](https://digital-strategy.ec.europa.eu/en/policies/regulatory-framework-ai)
- [AI Act Annex III](https://ai-act-service-desk.ec.europa.eu/en/ai-act/annex-3)
- [Datatilsynet DPIA guidance](https://www.datatilsynet.no/rettigheter-og-plikter/virksomhetenes-plikter/vurdering-av-personvernkonsekvenser/)
