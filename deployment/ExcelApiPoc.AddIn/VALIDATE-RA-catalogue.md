# Robotic Audit catalogue preview

Source: RA_templates_20261221.xlsx (145 distinct identifiers). Display order follows workflow step and numeric identifier, with suffixes after their parent identifiers; the saved Gelnica pages were used to check the workflow mapping. 14 HDR entries are rendered as headings, 6006 (NUMBER) is excluded, and 130 document candidates are retained without entity filtering. Names are decoded/cleaned; the note for 6008 is retained in the JSON resource. The real audit period is not inferred from transaction dates.

## Manual validation in Windows Excel
- Build Release using the existing .NET Framework 4.8 build/packaging workflow.
- Open an audit workbook (new or existing). Select API PoC > Robotic Audit > RA Document Catalogue.
- Verify Dokumenty RA has 10 workflow headings, 14 nested headings, and 130 document candidates; 01–06 remain text and all eleven suffix-a entries appear in Step 4.
- Verify Navigation lists the new worksheet and Home returns to Navigation.
- Select the command again; the existing worksheet is activated without overwriting it.
- Confirm the preview has no external document links and no HTTP traffic. No automatic workbook-generation, SQL or API changes.

## Deferred
Agree with RA on server-issued category and per-file URLs, stable file IDs and availability, authentication, lifetime and audit-period semantics. The writer accepts a category URL dictionary and explicit fiscal year/audit end; it does not calculate signatures. When the contract is agreed, add the retrieval and update command (including existing preview migration). Forms and entity applicability need endpoint confirmation. Do not treat a missing URL as missing documentation.
