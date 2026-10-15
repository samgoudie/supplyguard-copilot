# Security and safe use

This repository is a synthetic reference implementation, not a production medicines service.

Do not open issues containing credentials, patient data, tenant tokens or confidential stock/pricing. Use GitHub private vulnerability reporting where available, otherwise contact the repository owner privately before disclosing details.

Never commit `.env`, Function `local.settings.json`, Azure CLI caches, raw sign-in responses or deployment secrets. Managed identities are the intended Azure service authentication mechanism. The local Replay profile must not be enabled in a shared Azure deployment.

External actions are simulated by design. Do not connect real purchasing/reporting endpoints without a separate reviewed integration and explicit approval.
