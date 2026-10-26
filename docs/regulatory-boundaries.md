# Regulatory boundaries and production gates

This document is engineering scoping, not legal advice or certification. Reference date: 15 October 2026. Confirm the law in force and current official forms before any real pilot.

## Mandatory acceptance requirements - 26 October 2026

The owner confirmed that the use case's EU pharmaceutical shortage rules, EMA ESMP, GDPR and Norwegian Health Registry Act are requirements to adhere to, not optional context. Synthetic fixtures do not waive applicable duties. Do not treat the conditional US experiment assessment below as compliance clearance or authorisation to provision.

| Requirement | Required design and acceptance evidence |
|---|---|
| Pharmaceutical shortage rules | Map the broad strategy reference to applicable binding instruments, duty holders, product scope, notification timing and updates. DMP currently requires marketing-authorisation holders to notify supply interruptions at least two months ahead and in all cases as soon as possible; the forecasting target is not a substitute for that duty. Use current national forms and guidance. |
| EMA ESMP | Establish the authorised reporting role and scenario. Routine reporting of centrally authorised product shortages by marketing-authorisation holders differs from national-authority/holder reporting in preparedness and crisis scenarios. Validate the applicable current format/interface and authorised test route before claiming integration. National notification and ESMP reporting are not interchangeable. |
| GDPR | Document actual personal-data flows including reviewer identities and logs; lawful basis, controller/processor responsibilities, minimisation, access, retention, contracts and DPIA screening. Any relevant non-EEA transfer needs an applicable mechanism and assessment. Neither synthetic medicine values nor encryption/private endpoints clear this gate alone. |
| Norwegian Health Registry Act | Assess actual data and purpose against sections 2-3: the Act defines health information in terms of personal health data and scopes its processing. Avoid introducing patient-level or indirectly identifiable health information into this demonstrator. Document applicability with the responsible organisation rather than asserting either automatic application or blanket exemption. |

**Current disposition:** the US trial is not cleared against these acceptance requirements. Prefer an EU/EEA capacity consistent with the existing architecture, but do not claim that region choice alone establishes compliance. No new capacity cost is approved. Local synthetic notebook preparation can proceed without moving operational data while capacity and compliance gates remain open. Real reporting, partner writes and clinical use remain disabled.

## US Fabric trial assessment - 26 October 2026

Reviewed the original `usecase.md` from the earlier architecture workspace as well as the repository's regulatory and design decisions. The original attachment is not reproduced here.

**Conclusion:** the use case does not explicitly prohibit US hosting. An isolated US trial containing independently generated, non-personal synthetic inventory/history could be a justified capstone exception, subject to owner and tenant-policy approval. It is not evidence that US hosting is approved for a real Norwegian agency, nor does it meet the current Sweden/EU architecture unchanged. No such exception has yet been approved and no Fabric resource has been provisioned.

| Requirement / boundary | Assessment |
|---|---|
| Norway operating region; EMA coordination | These describe the organisation and business process, not an explicit cloud data-residency rule. Agency procurement, confidentiality and security requirements still need verification for a real deployment. |
| Alternative sourcing in EU/EEA markets | This constrains the supplier search/business process; it does not itself specify where analytical compute must run. |
| No patient-level data required | This reduces scope, not all privacy duties. Independently generated non-personal values differ from pseudonymised real records or synthetic data derived from identifiable source records. Reviewer identities, contacts, audit logs and service metadata still need appropriate handling. |
| GDPR and Norwegian regulatory context | GDPR is not a blanket ban on US hosting. Personal-data transfers outside the EEA need a valid applicable Chapter V route; US adequacy applies to covered recipients certified under the EU-US Data Privacy Framework, not every US recipient or workload automatically. Other lawful-processing, security and contractual duties remain. No recipient/service-specific transfer review has been completed here. |
| Current engineering decision | `decisions.md` targets Sweden Central and explicitly permits EU Data Zone inference, with no Global model fallback. A US Lakehouse must be labelled as a separate demonstration exception; it cannot be presented as meeting that geography boundary. Existing inference remains unchanged. |
| Fabric placement and connectivity | Content in a West Central US capacity is stored/processed in that geography, with some metadata remaining in the tenant home region. Private networking does not change geography. The external tenant's workspace identity cannot be assumed to authenticate to the demo tenant; connectivity remains unverified. |

For a bounded US experiment, generate stock, demand, supplier, delivery and forecast data directly in the Lakehouse. Do not copy operational SQL cases, approver identities, evidence, real partner data, application logs or secrets. Keep the operational app, ledger and inference in their existing geography. Platform sign-in/audit metadata still exists and remains subject to the tenant's governance; describing the dataset as synthetic does not make the whole service anonymous.

Keep integrated private forecast publication, real feeds, agency operations and any production claim behind the existing region, identity, network and legal gates. An EU/EEA capacity remains the lower-friction fit for the intended architecture; the US trial is a cost-saving demonstration option, not a regulatory compliance shortcut.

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
- [Datatilsynet: transfers of personal data outside the EEA](https://www.datatilsynet.no/rettigheter-og-plikter/virksomhetenes-plikter/overforing-av-personopplysninger-ut-av-eos/)
- [Datatilsynet: adequacy decisions and certified US recipients](https://www.datatilsynet.no/rettigheter-og-plikter/virksomhetenes-plikter/overforing-av-personopplysninger-ut-av-eos/omrader-med-tilstrekkelig-beskyttelsesniva/)
- [Fabric Multi-Geo placement and metadata limitations](https://learn.microsoft.com/en-us/fabric/admin/service-admin-premium-multi-geo)
- [Norwegian Health Registry Act, especially sections 2-3 and 6](https://lovdata.no/dokument/NL/lov/2014-06-20-43)
