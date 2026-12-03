using ExcelApiPoc.Api.Models;
using ExcelApiPoc.Api.Models.AccountingEntities;
using RegisterUz.Sync;

namespace ExcelApiPoc.Api.Data;

public sealed class AuditCalculationPackageService
{
    private readonly CalculationReportCandidateRepository _candidateRepository;
    private readonly AuditTemplatePackageRepository _templatePackageRepository;
    private readonly RegisterUzOnDemandLoadService _onDemandLoadService;

    public AuditCalculationPackageService(
        CalculationReportCandidateRepository candidateRepository,
        AuditTemplatePackageRepository templatePackageRepository,
        RegisterUzOnDemandLoadService onDemandLoadService)
    {
        _candidateRepository = candidateRepository;
        _templatePackageRepository = templatePackageRepository;
        _onDemandLoadService = onDemandLoadService;
    }

    public async Task<AuditCalculationPackageV1?> GetAsync(
        string ico,
        int fiscalYear,
        CancellationToken cancellationToken, DateTime? periodStart = null, DateTime? periodEnd = null, bool allowPriorPeriodTemplate = false)
    {
        var period = CalculationPeriod.Resolve(fiscalYear, periodStart, periodEnd);
        if (!await _candidateRepository.AccountingEntityExistsAsync(
                ico,
                cancellationToken))
        {
            try
            {
                await _onDemandLoadService.LoadByIcoAsync(
                    ico,
                    cancellationToken);
            }
            catch (RegisterUzAccountingEntityNotFoundException)
            {
                return null;
            }

            if (!await _candidateRepository.AccountingEntityExistsAsync(
                    ico,
                    cancellationToken))
            {
                return null;
            }
        }

        IReadOnlyList<CalculationReportCandidate> candidates =
            await _candidateRepository.GetAsync(
                ico,
                fiscalYear,
                cancellationToken, period.Start, period.End);

        bool templateOnly = false;
        if (candidates.Count == 0 && allowPriorPeriodTemplate &&
            !await _candidateRepository.HasStatementAsync(ico, period, cancellationToken))
        {
            candidates = await _candidateRepository.GetPriorTemplateCandidatesAsync(ico, period, cancellationToken);
            templateOnly = candidates.Count > 0;
        }
        if (candidates.Count == 0)
        {
            string availability = await _candidateRepository.DescribePeriodAsync(ico, period, cancellationToken);
            throw new CalculationPackageSelectionException(CalculationPackageSelectionFailure.NoCalculationReport,
                $"No eligible mapped calculation report for IČO '{ico}', period {period.FromMonth} to {period.ToMonth}. " + availability);
        }

        CalculationReportCandidate candidate =
            templateOnly
                ? CalculationReportCandidateSelection.SelectPriorTemplate(candidates, ico, fiscalYear)
                : CalculationReportCandidateSelection.SelectExactlyOne(candidates, ico, fiscalYear);

        AuditTemplatePackageV2 package =
            await _templatePackageRepository.GetPackageV2Async(
                candidate.RegisterUzTemplateId,
                candidate.FrameworkCode,
                fiscalYear,
                cancellationToken);

        if (package.AccountFrameworkId != candidate.AccountFrameworkId)
        {
            throw new AuditTemplatePackageV2ResolutionException(
                AuditTemplatePackageV2ResolutionFailure.InconsistentConfiguration,
                "The calculation-template mapping and resolved package reference " +
                "different accounting frameworks.");
        }

        return CreateSelection(candidate, period, fiscalYear, package, templateOnly);
    }

    public static AuditCalculationPackageV1 CreateSelection(CalculationReportCandidate candidate,
        CalculationPeriod period, int fiscalYear, AuditTemplatePackageV2 package, bool templateOnly)
    {
        return new AuditCalculationPackageV1
        {
            ContractVersion = templateOnly ? 2 : 1,
            SelectionSource = templateOnly ? "PriorPeriodTemplate" : "ExactPeriodFiling",
            SelectionNotice = templateOnly
                ? $"No official filing for {period.FromMonth} to {period.ToMonth} is available locally. " +
                  $"Calculation template {candidate.RegisterUzTemplateId} is identified from filing {candidate.FinancialReportId} " +
                  $"({candidate.PeriodFrom} to {candidate.PeriodTo}) and validated for fiscal year {fiscalYear}. " +
                  "Current-period official comparisons are unavailable; prior-period figures are not substituted."
                : null,
            TemplateEvidenceStatementId = candidate.FinancialStatementId,
            TemplateEvidenceReportId = candidate.FinancialReportId,
            TemplateEvidencePeriodFrom = templateOnly ? candidate.PeriodFrom : period.FromMonth,
            TemplateEvidencePeriodTo = templateOnly ? candidate.PeriodTo : period.ToMonth,
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Ico = candidate.Ico,
            FiscalYear = fiscalYear,
            PeriodStart = period.Start, PeriodEnd = period.End,
            RegisterUzEntityId = candidate.RegisterUzEntityId,
            EntityName = candidate.EntityName,
            LegalFormCode = candidate.LegalFormCode,
            FinancialStatementId = templateOnly ? null : candidate.FinancialStatementId,
            FinancialReportId = templateOnly ? null : candidate.FinancialReportId,
            RegisterUzTemplateId = candidate.RegisterUzTemplateId,
            CalculationPackage = package
        };
    }
}
