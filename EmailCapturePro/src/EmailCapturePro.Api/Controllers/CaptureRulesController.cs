using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Services;
using EmailCapturePro.Domain.Entities;
using EmailCapturePro.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmailCapturePro.Api.Controllers;

[ApiController]
[Route("api/capture-rules")]
public class CaptureRulesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;

    public CaptureRulesController(ApplicationDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CaptureRuleResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _db.CaptureRules
            .Where(r => r.TenantId == _tenantContext.TenantId)
            .OrderBy(r => r.Priority)
            .Select(r => new CaptureRuleResponseDto(
                r.Id, r.Name, r.Priority, r.IsActive, r.TargetDocumentType,
                r.SubjectContains, r.BodyContains, r.SenderContains, r.FileNamePattern, r.SenderDomain))
            .ToListAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<CaptureRuleResponseDto>> Create([FromBody] CreateCaptureRuleRequest request, CancellationToken cancellationToken)
    {
        var entity = new CaptureRule
        {
            TenantId = _tenantContext.TenantId,
            Name = request.Name,
            Priority = request.Priority,
            TargetDocumentType = request.TargetDocumentType,
            SubjectContains = request.SubjectContains,
            BodyContains = request.BodyContains,
            SenderContains = request.SenderContains,
            FileNamePattern = request.FileNamePattern,
            SenderDomain = request.SenderDomain,
            KeywordsJson = request.KeywordsJson
        };

        _db.CaptureRules.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetAll), new CaptureRuleResponseDto(
            entity.Id, entity.Name, entity.Priority, entity.IsActive, entity.TargetDocumentType,
            entity.SubjectContains, entity.BodyContains, entity.SenderContains, entity.FileNamePattern, entity.SenderDomain));
    }
}

[ApiController]
[Route("api/mfiles-mappings")]
public class MFilesMappingsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;

    public MFilesMappingsController(ApplicationDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MFilesMappingResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _db.MFilesMappings
            .Where(m => m.TenantId == _tenantContext.TenantId)
            .Select(m => new MFilesMappingResponseDto(
                m.Id, m.Name, m.VaultId, m.ObjectTypeId, m.ClassId,
                m.WorkflowId, m.WorkflowStateId, m.DocumentType, m.BusinessPartyType, m.IsDefault))
            .ToListAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<MFilesMappingResponseDto>> Create([FromBody] CreateMFilesMappingRequest request, CancellationToken cancellationToken)
    {
        var entity = new MFilesMapping
        {
            TenantId = _tenantContext.TenantId,
            Name = request.Name,
            VaultId = request.VaultId,
            ObjectTypeId = request.ObjectTypeId,
            ClassId = request.ClassId,
            WorkflowId = request.WorkflowId,
            WorkflowStateId = request.WorkflowStateId,
            DocumentType = request.DocumentType,
            BusinessPartyType = request.BusinessPartyType,
            PropertiesJson = request.PropertiesJson,
            IsDefault = request.IsDefault
        };

        _db.MFilesMappings.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetAll), new MFilesMappingResponseDto(
            entity.Id, entity.Name, entity.VaultId, entity.ObjectTypeId, entity.ClassId,
            entity.WorkflowId, entity.WorkflowStateId, entity.DocumentType, entity.BusinessPartyType, entity.IsDefault));
    }
}

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService) => _dashboardService = dashboardService;

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken cancellationToken) =>
        Ok(await _dashboardService.GetSummaryAsync(cancellationToken));
}
