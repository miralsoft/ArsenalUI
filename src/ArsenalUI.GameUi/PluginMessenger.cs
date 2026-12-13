using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace ArsenalUI.GameUi;

/// <summary>
/// The plugin's voice outside its windows, alike in every MIRAL plugin: chat lines tagged with
/// the plugin's name in one colour, errors in the game's error style, and notifications that can
/// also play the game's chat sound and echo to the chat.
/// </summary>
public sealed class PluginMessenger : IDisposable
{
    private readonly IChatGui chat;
    private readonly Dictionary<Action, (uint Id, DalamudLinkPayload Payload)> links = [];
    private uint nextLink = 1;
    private readonly INotificationManager? notifications;

    /// <summary>A messenger that tags lines with <paramref name="tag"/> in the UI colour <paramref name="tagColor"/>.</summary>
    public PluginMessenger(IChatGui chat, string tag, INotificationManager? notifications = null, ushort tagColor = 37)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(tag);
        this.chat = chat;
        this.notifications = notifications;
        Tag = tag;
        TagColor = tagColor;
    }

    /// <summary>The tag before every line, usually the plugin's short name.</summary>
    public string Tag { get; set; }

    /// <summary>The game UI colour of the tag.</summary>
    public ushort TagColor { get; set; }

    /// <summary>The game chat sound played with <see cref="Notify"/> when asked for, 1 to 16.</summary>
    public uint Sound { get; set; } = 6;

    /// <summary>Writes a line to the chat, tagged.</summary>
    public void Print(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        chat.Print(message, Tag, TagColor);
    }

    /// <summary>
    /// Writes a line with a link at its end that runs <paramref name="onClick"/> when the player
    /// clicks it in the chat, for example "Open the list". The same action reuses its link.
    /// </summary>
    public void PrintWithLink(string message, string linkText, Action onClick)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(linkText);
        ArgumentNullException.ThrowIfNull(onClick);
        if (!links.TryGetValue(onClick, out var link))
        {
            var id = nextLink++;
            link = (id, chat.AddChatLinkHandler(id, (_, _) => onClick()));
            links[onClick] = link;
        }

        var text = new SeStringBuilder()
            .AddText(message + " ")
            .Add(link.Payload)
            .AddUiForeground(linkText, 500)
            .Add(RawPayload.LinkTerminator)
            .Build();
        chat.Print(text, Tag, TagColor);
    }

    /// <summary>Writes a line ending in the game's own item link, which the player can hover and click as in any chat.</summary>
    public void PrintItem(string message, uint itemId, string itemName, bool highQuality = false)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(itemName);
        var text = new SeStringBuilder()
            .AddText(message + " ")
            .Add(new ItemPayload(itemId, highQuality))
            .AddUiForeground(highQuality ? itemName + " \uE03C" : itemName, 549)
            .Add(RawPayload.LinkTerminator)
            .Build();
        chat.Print(text, Tag, TagColor);
    }

    /// <summary>Removes the chat links this messenger registered; call it when the plugin unloads.</summary>
    public void Dispose()
    {
        foreach (var (id, _) in links.Values)
        {
            chat.RemoveChatLinkHandler(id);
        }

        links.Clear();
    }

    /// <summary>Writes an error line to the chat, tagged.</summary>
    public void PrintError(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        chat.PrintError(message, Tag, TagColor);
    }

    /// <summary>
    /// Shows a Dalamud notification, and optionally plays the chat sound and writes the text to the
    /// chat as well; without a notification manager it falls back to the chat.
    /// </summary>
    public void Notify(string title, string text, ToastKind kind = ToastKind.Info, bool sound = false, bool echo = false)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(text);
        if (notifications is not null)
        {
            notifications.AddNotification(new Dalamud.Interface.ImGuiNotification.Notification
            {
                Title = title,
                Content = text,
                Type = kind switch
                {
                    ToastKind.Success => NotificationType.Success,
                    ToastKind.Warning => NotificationType.Warning,
                    ToastKind.Error => NotificationType.Error,
                    _ => NotificationType.Info,
                },
            });
        }

        if (echo || notifications is null)
        {
            if (kind == ToastKind.Error)
            {
                PrintError(text);
            }
            else
            {
                Print(text);
            }
        }

        if (sound)
        {
            try
            {
                UIGlobals.PlayChatSoundEffect(Math.Clamp(Sound, 1u, 16u));
            }
#pragma warning disable CA1031 // A sound that cannot play is not worth an error.
            catch (Exception)
#pragma warning restore CA1031
            {
            }
        }
    }
}
