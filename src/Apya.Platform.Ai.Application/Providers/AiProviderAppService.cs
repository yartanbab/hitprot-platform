using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Apya.Platform.Ai.Permissions;
using Apya.Platform.Ai.Providers.Dtos;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Encryption;

namespace Apya.Platform.Ai.Providers;

[Authorize(AiPermissions.Providers.Default)]
public class AiProviderAppService : ApplicationService, IAiProviderAppService
{
    private readonly IRepository<AiProviderConfig, Guid> _repository;
    private readonly IStringEncryptionService _encryptionService;

    public AiProviderAppService(
        IRepository<AiProviderConfig, Guid> repository,
        IStringEncryptionService encryptionService)
    {
        _repository = repository;
        _encryptionService = encryptionService;
    }

    public async Task<List<AiProviderConfigDto>> GetListAsync()
    {
        var list = await _repository.GetListAsync();
        return list
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.DisplayName)
            .Select(MapToDto)
            .ToList();
    }

    public async Task<AiProviderConfigDto> GetAsync(Guid id)
    {
        return MapToDto(await _repository.GetAsync(id));
    }

    [Authorize(AiPermissions.Providers.Manage)]
    public async Task<AiProviderConfigDto> CreateAsync(CreateUpdateAiProviderConfigDto input)
    {
        // "Kendi modelimiz" adresi serbesttir; kurum tanımlayabilseydi sunucu iç ağa istek atıp cevabı ona
        // gösterirdi (SSRF). Bu yüzden yalnız host tanımlar, kurumlar host'un ucunu kullanır.
        if (input.Provider == AiProviderType.OpenAiCompatible && CurrentTenant.Id != null)
            throw new BusinessException(PlatformDomainErrorCodes.AiProviderHostOnly);

        var config = new AiProviderConfig(
            GuidGenerator.Create(),
            input.Provider,
            input.DisplayName,
            input.Model,
            EncryptOrNull(input.ApiKey),
            CurrentTenant.Id);
        ApplyEndpoint(config, input.Endpoint);

        if (input.IsEnabled) config.Enable(); else config.Disable();

        await _repository.InsertAsync(config, autoSave: true);

        if (input.IsDefault)
            await SetDefaultInternalAsync(config);

        return MapToDto(config);
    }

    [Authorize(AiPermissions.Providers.Manage)]
    public async Task<AiProviderConfigDto> UpdateAsync(Guid id, CreateUpdateAiProviderConfigDto input)
    {
        var config = await _repository.GetAsync(id);

        config.SetDisplayName(input.DisplayName);
        config.SetModel(input.Model);
        ApplyEndpoint(config, input.Endpoint);

        // Blank key on edit means "keep the existing key".
        if (!string.IsNullOrWhiteSpace(input.ApiKey))
            config.SetApiKey(_encryptionService.Encrypt(input.ApiKey)!);

        if (input.IsEnabled) config.Enable(); else config.Disable();

        await _repository.UpdateAsync(config, autoSave: true);

        if (input.IsDefault)
            await SetDefaultInternalAsync(config);

        return MapToDto(config);
    }

    [Authorize(AiPermissions.Providers.Manage)]
    public async Task DeleteAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }

    [Authorize(AiPermissions.Providers.Manage)]
    public async Task SetDefaultAsync(Guid id)
    {
        var config = await _repository.GetAsync(id);
        await SetDefaultInternalAsync(config);
    }

    private async Task SetDefaultInternalAsync(AiProviderConfig config)
    {
        var others = await _repository.GetListAsync(x => x.IsDefault && x.Id != config.Id);
        foreach (var other in others)
        {
            other.ClearDefault();
            await _repository.UpdateAsync(other);
        }

        config.MarkDefault();
        await _repository.UpdateAsync(config, autoSave: true);
    }

    [Authorize(AiPermissions.Providers.Manage)]
    public async Task<AiProviderTestResultDto> TestConnectionAsync(Guid id)
    {
        var config = await _repository.GetAsync(id);
        if (config.Provider != AiProviderType.OpenAiCompatible || config.Endpoint == null)
            throw new BusinessException(PlatformDomainErrorCodes.AiProviderEndpointInvalid);

        var apiKey = config.HasApiKey ? _encryptionService.Decrypt(config.ApiKey!) : null;
        var settings = new AiOwnModelSettings(config.Endpoint, config.Model, string.IsNullOrWhiteSpace(apiKey) ? null : apiKey);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = await OpenAiCompatibleProvider.SendAsync(
                LazyServiceProvider.LazyGetRequiredService<IHttpClientFactory>(), settings,
                "Kısa cevap ver.", "Yalnız 'tamam' yaz.", Logger);
            return new AiProviderTestResultDto
            {
                Success = true,
                DurationMs = stopwatch.ElapsedMilliseconds,
                Message = result.Response.Length > 200 ? result.Response[..200] : result.Response
            };
        }
        catch (AiProviderException ex)
        {
            // Deneme host'a özeldir: ağ hatasının ayrıntısı (adres, ret nedeni) burada gösterilir.
            var detail = ex.InnerException is HttpRequestException inner ? " " + inner.Message : string.Empty;
            return new AiProviderTestResultDto { Success = false, DurationMs = stopwatch.ElapsedMilliseconds, Message = ex.Message + detail };
        }
        catch (TaskCanceledException)
        {
            return new AiProviderTestResultDto { Success = false, DurationMs = stopwatch.ElapsedMilliseconds, Message = "Zaman aşımı." };
        }
    }

    /// <summary>Uç yalnız "Kendi modelimiz"de anlamlıdır ve orada zorunludur; diğer türlerde temizlenir.</summary>
    private static void ApplyEndpoint(AiProviderConfig config, string? endpoint)
    {
        if (config.Provider != AiProviderType.OpenAiCompatible)
        {
            config.SetEndpoint(null);
            return;
        }
        if (string.IsNullOrWhiteSpace(endpoint))
            throw new BusinessException(PlatformDomainErrorCodes.AiProviderEndpointInvalid);
        config.SetEndpoint(endpoint);
    }

    private string? EncryptOrNull(string? plain) =>
        string.IsNullOrWhiteSpace(plain) ? null : _encryptionService.Encrypt(plain);

    private static AiProviderConfigDto MapToDto(AiProviderConfig c) => new()
    {
        Id = c.Id,
        Provider = c.Provider,
        DisplayName = c.DisplayName,
        Model = c.Model,
        HasApiKey = c.HasApiKey,
        Endpoint = c.Endpoint,
        IsDefault = c.IsDefault,
        IsEnabled = c.IsEnabled
    };
}
