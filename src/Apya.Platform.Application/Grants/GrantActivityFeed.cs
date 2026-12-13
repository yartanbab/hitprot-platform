using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Grants.Dtos;

namespace Apya.Platform.Grants;

/// <summary>
/// Süreç akışı: mesaj, evrak sürümü ve olay kayıtlarını tek çizgide birleştirir, yeniden eskiye.
/// Danışman detayı ile hibe dosyasının Özet'i aynı akışı okur.
/// </summary>
internal static class GrantActivityFeed
{
    public static List<GrantDetailActivityDto> Build(
        List<GrantApplicationDocument> documents,
        List<GrantApplicationDocumentVersion> versions,
        List<GrantApplicationMessage> messages,
        List<GrantApplicationActivity> activities)
    {
        var byId = documents.ToDictionary(d => d.Id, d => d.Name);
        var feed = new List<GrantDetailActivityDto>();

        feed.AddRange(messages.Select(m => new GrantDetailActivityDto
        {
            At = m.CreationTime,
            ActorName = m.SenderName,
            ActorRole = m.SenderRole,
            Channel = GrantDetailActivityChannel.Message,
            Text = m.Body
        }));

        feed.AddRange(versions.Select(v => new GrantDetailActivityDto
        {
            At = v.CreationTime,
            ActorName = v.UploaderName,
            ActorRole = v.UploaderRole,
            Channel = GrantDetailActivityChannel.Document,
            DocumentName = byId.GetValueOrDefault(v.DocumentId),
            VersionNo = v.VersionNo,
            Text = v.Note
        }));

        feed.AddRange(activities.Select(a => new GrantDetailActivityDto
        {
            At = a.CreationTime,
            ActorName = a.ActorName,
            ActorRole = a.ActorRole,
            Channel = GrantDetailActivityChannel.Stage,
            Kind = a.Kind,
            Text = a.Context
        }));

        return feed.OrderByDescending(f => f.At).ToList();
    }
}
