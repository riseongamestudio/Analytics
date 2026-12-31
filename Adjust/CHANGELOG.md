# Change log

## [1.0.0] - 2026-12-31

- Forward separate DMA advertising choices from Consent while allowing the SDK to read ATT status; use generic revenue for unknown mediations and the Adjust settings icon.
- Add Adjust SDK 5.9.0 as an Analytics service with platform app tokens, dashboard event codes, impression revenue, purchase deduplication and external user IDs.
- Apply Consent before startup and on changes, including DMA sharing and measurement withdrawal; child-directed apps skip attribution. Consent owns ATT.
- Add automatic Sandbox/Production and log selection, Bootstrap integration, settings, CLI actions and validation.
- Require SPM-capable EDM4U for enabled iOS exports and warn when AppsFlyer and Adjust are both enabled.
