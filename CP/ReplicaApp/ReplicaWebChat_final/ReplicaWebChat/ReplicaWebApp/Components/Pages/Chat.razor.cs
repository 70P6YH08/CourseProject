using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.Services.Interfaces.DbInterfaces;
using System.Security.Claims;

namespace ReplicaWebApp.Components.Pages;

public partial class Chat : IDisposable
{
    [Inject]
    private IServiceScopeFactory Scopes { get; set; } = default!;

    [Inject]
    private AuthenticationStateProvider Auth { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Inject]
    private ILogger<Chat> Log { get; set; } = default!;

    [Inject]
    private ChatConnection Connection { get; set; } = default!;

    [Inject]
    private ChatUpdates Updates { get; set; } = default!;

    private Guid subscription;
    private int refreshPending;
    private readonly CancellationTokenSource stop = new();
    private readonly SemaphoreSlim gate = new(1);
    private CurrentUserDto? me;
    private Guid userId;
    private List<ConversationDto> chats = [];
    private List<SearchUserDto> found = [];
    private List<SearchUserDto> candidates = [];
    private ConversationDto? selected, menuChat;
    private SearchUserDto? preview;
    private InterlocutorDetailsDto? peer;
    private GroupDetailsDto? group;
    private record Row(Guid Id, Guid Sender, string Name, string Text, DateTime Time, bool Edited);
    private List<Row> rows = [];
    private Row? menuMessage, editing;
    private string draft = "";
    string query = "";
    string panel = "";
    string status = "";
    string filter = "";
    string groupName = "";
    string description = "";
    string inviteQuery = "";
    string menuStyle = "";
    private string? error;
    private bool info;
    private bool filterOpen;
    private bool more;
    private bool forceScroll;
    private int limit = 60;
    private DateTime nextHeartbeat;
    private string? appliedTheme;

    private bool Owner => group?.GroupMembers
        .Any(x => x.UserId == userId && x.RoleName == "owner") == true;

    private static string Stamp(DateTime? lastActionTime)
        => lastActionTime is { } time && time.Year > 1 ? time.ToString("dd.MM HH:mm") + " UTC" : "";

    private string Presence(Guid user, DateTime? lastActionTime)
        => Updates.Online(user)
            ? "В сети"
            : lastActionTime == null
                ? "Не в сети"
                : "Был(а) " + Stamp(lastActionTime);

    protected override async Task OnInitializedAsync()
    {
        var principal = (await Auth.GetAuthenticationStateAsync()).User;

        userId = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await Run(Refresh);

        subscription = Updates.Subscribe(userId, QueueRefresh);
        _ = Poll();
    }

    private async Task Run(Func<IServiceProvider, Task> action)
    {
        await gate.WaitAsync();

        try
        {
            if (stop.IsCancellationRequested || !await Connection.IsCurrentAsync())
                return;
            using var scope = Scopes.CreateScope();

            me = await scope.ServiceProvider
                .GetRequiredService<IUserService>()
                .GetCurrentUserByIdAsync(userId);

            await action(scope.ServiceProvider);
        }
        catch (Exception ex)
        {
            Log.LogWarning(ex, "Chat operation failed");
            error = ex is InvalidOperationException or UnauthorizedAccessException
                && ex.Message.Any(c => c >= 'А' && c <= 'я')
                    ? ex.Message
                    : "Не удалось обновить чат. Проверьте подключение.";

        }
        finally
        {
            gate.Release();
        }
    }

    private void QueueRefresh()
    {
        if (Interlocked.Exchange(ref refreshPending, 1) != 0
            || stop.IsCancellationRequested
            || !Connection.Connected)
            return;

        _ = InvokeAsync(async () =>
        {
            try
            {
                await Run(Refresh);
            }
            finally
            {
                Interlocked.Exchange(ref refreshPending, 0);
            }

            if (!stop.IsCancellationRequested)
                StateHasChanged();
        });
    }

    private IEnumerable<Guid> Audience()
        => group?.GroupMembers.Select(x => x.UserId)
            ?? new[]
            {
                userId,
                selected?.PeerId ?? preview?.UserId ?? Guid.Empty
            };

    private async Task Poll()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));

        try
        {
            while (await timer.WaitForNextTickAsync(stop.Token))
                QueueRefresh();
        }
        catch (OperationCanceledException) { }
    }

    protected override async Task OnAfterRenderAsync(bool first)
    {
        if (me != null && appliedTheme != me.Theme)
        {
            appliedTheme = me.Theme;
            await JS.InvokeVoidAsync("replica.theme", me.Theme, false);
        }
        var scroll = forceScroll;
        forceScroll = false;
        await JS.InvokeVoidAsync("replica.scroll", scroll);
    }

    private Task ReloadMe()
        => Run(_ => Task.CompletedTask);

    private async Task Refresh(IServiceProvider sp)
    {
        if (DateTime.UtcNow >= nextHeartbeat)
        {
            await sp.GetRequiredService<IUserService>()
                .UpdateLastActionAsync(userId);

            nextHeartbeat = DateTime.UtcNow.AddSeconds(24);
        }
        var list = await sp.GetRequiredService<IConversationService>()
            .GetConversationListAsync(userId);

        chats = (list ?? []).OrderByDescending(x => x.LastMessageDateTime)
            .ThenBy(x => x.ChatName)
            .ToList();

        if (selected == null)
            return;

        selected = chats.FirstOrDefault(x => x.ChatId == selected.ChatId);

        if (selected == null)
        {
            Reset();
            return;
        }

        await Read(sp);
    }

    private async Task Read(IServiceProvider sp)
    {
        if (selected == null)
            return;

        var chatId = selected.ChatId;

        var messages = sp.GetRequiredService<IMessageService>();

        if (selected.IsGroup)
        {
            group = await sp.GetRequiredService<IGroupService>()
                .GetGroupDetailsAsync(userId, chatId);

            status = $"Участников: {group.MembersCount} · в сети: {group.GroupMembers
                    .Count(x => Updates.Online(x.UserId))}";

            var groupMessages = await messages.GetGroupMessagesByChatIdAsync(
                userId,
                chatId,
                limit + 1,
                filter.Trim());

            rows = groupMessages.Select(m => new Row
            (
                m.MessageId,
                m.SenderId,
                m.SenderName,
                m.Content,
                m.CreatedDateTime,
                m.EditedDateTime != null)
            ).ToList();
        }
        else
        {
            peer = await sp.GetRequiredService<IInterlocutorService>()
                .GetInterlocutorDetailsAsync(selected.PeerId!.Value);

            status = Presence(peer.UserId, peer.LastActionDateTime);

            var privateMessages = await messages.GetPrivateMessagesByChatIdAsync(
                userId,
                chatId,
                limit + 1,
                filter.Trim());

            rows = privateMessages.Select(m => new Row
            (
                m.MessageId,
                m.SenderId,
                "",
                m.Content,
                m.CreatedDateTime,
                m.EditedDateTime != null)
            ).ToList();
        }

        more = rows.Count > limit;

        if (more)
            rows.RemoveAt(0);

        if (selected.UnreadMessageCount > 0 && filter.Length == 0)
        {
            await messages.MarkReadAsync(userId, chatId);
            selected.UnreadMessageCount = 0;
        }
    }

    private void Reset()
    {
        selected = null;
        preview = null;
        peer = null;
        group = null;
        rows = [];
        info = false;
        filterOpen = false;
        draft = "";
        filter = "";
        status = "";
        editing = null;
        limit = 60;
        more = false;
        panel = "";
        CloseMenu();
    }
    private Task Open(ConversationDto conversationDto)
        => Run(async sp =>
        {
            Reset();
            selected = conversationDto;
            forceScroll = true;
            await Read(sp);
        });

    private Task OpenPerson(SearchUserDto searchUserDto)
        => Run(async sp =>
        {
            Reset();
            query = "";
            found = [];
            selected = chats.FirstOrDefault(x => x.PeerId == searchUserDto.UserId);

            if (selected != null)
            {
                forceScroll = true;
                await Read(sp);
                return;
            }
            preview = searchUserDto;
            peer = await sp.GetRequiredService<IInterlocutorService>()
                .GetInterlocutorDetailsAsync(searchUserDto.UserId);

            status = Presence(peer.UserId, peer.LastActionDateTime);
        });

    private Task Search()
        => Run(async sp => found = (
            (await sp.GetRequiredService<IUserService>()
                .SearchUsersAsync(query)) ?? [])
                .Where(x => x.UserId != userId)
                .ToList());

    private Task Older()
        => Run(async sp =>
        {
            limit += 60;
            await Read(sp);
        });

    private Task ChangeFilter() =>
        Run(async sp =>
        {
            limit = 60;
            await Read(sp);
        });

    private Task ToggleFilter()
    {
        filterOpen = !filterOpen;
        filter = "";
        return ChangeFilter();
    }

    private void ToggleInfo()
        => info = !info;
    private void CancelEdit()
    {
        editing = null;
        draft = "";
    }

    private Task Send()
        => Run(async sp =>
        {
            var recipients = Audience().ToArray();
            var content = draft.Trim();

            if (content.Length is 0 or > 500)
                return;

            var messages = sp.GetRequiredService<IMessageService>();

            if (selected == null && preview != null)
            {
                var chatId = await sp.GetRequiredService<IInterlocutorService>()
                    .CreatePrivateChatAsync(userId, preview.UserId, content);

                selected = new()
                {
                    ChatId = chatId
                };
                preview = null;
            }
            else if (selected != null)
            {
                if (editing != null)
                    await messages.UpdateMessageAsync(userId, new()
                    {
                        ChatId = selected.ChatId,
                        MessageId = editing.Id,
                        Content = content
                    });

                else
                    await messages.CreateMessageAsync(userId, new()
                    {
                        ChatId = selected.ChatId,
                        Content = content
                    });
            }

            CancelEdit();

            forceScroll = true;
            Updates.Notify(recipients);
            await Refresh(sp);
        });

    private void Menu(MouseEventArgs e, ConversationDto? conversationDto, Row? message)
    {
        menuChat = conversationDto;
        menuMessage = message;
        menuStyle = FormattableString.Invariant($"""
            left:clamp(.5rem,{e.ClientX}px,calc(100vw - 15rem));
            top:clamp(.5rem,{e.ClientY}px,calc(100dvh - 9rem))
            """);
    }

    private void CloseMenu()
    {
        menuChat = null;
        menuMessage = null;
    }

    private void BeginEdit()
    {
        editing = menuMessage;
        draft = editing!.Text;
        CloseMenu();
    }

    private Task DeleteMessage(bool everyone)
        => Run(async sp =>
        {
            if (menuMessage == null || menuChat == null)
                return;

            var message = menuMessage;
            var chatId = menuChat.ChatId;
            CloseMenu();

            if (!await Confirm(everyone
                ? "Удалить сообщение у всех?"
                : "Удалить сообщение у себя?"))
                return;

            var messageService = sp.GetRequiredService<IMessageService>();

            if (everyone)
                await messageService.DeleteMessageForEveryoneByIdAsync(userId, chatId, message.Id);
            else
                await messageService.DeleteMessageForMyselfByIdAsync(userId, chatId, message.Id);

            if (everyone)
                Updates.Notify(Audience());

            if (editing?.Id == message.Id)
                CancelEdit();

            await Refresh(sp);
        });

    private Task ClearHistory()
        => Run(async sp =>
        {
            if (menuChat == null)
                return;

            var conversationDto = menuChat;
            CloseMenu();

            if (!await Confirm($"Очистить историю «{conversationDto.ChatName}» у себя?"))
                return;

            await sp.GetRequiredService<IChatService>()
                .ClearChatAsync(conversationDto.ChatId, userId);

            await Refresh(sp);
        });

    private Task DropChat()
        => Run(async sp =>
        {
            if (menuChat == null)
                return;

            var conversationDto = menuChat;
            CloseMenu();

            if (!await Confirm(conversationDto.IsGroup
                ? $"Выйти из группы «{conversationDto.ChatName}»?"
                : $"Удалить чат «{conversationDto.ChatName}» у себя?"))
                return;

            if (conversationDto.IsGroup)
                await sp.GetRequiredService<IGroupService>()
                    .LeaveGroupAsync(userId, conversationDto.ChatId);
            else
                await sp.GetRequiredService<IChatService>()
                    .DeleteChatForMyselfByIdAsync(conversationDto.ChatId, userId);

            await Refresh(sp);
        });

    private ValueTask<bool> Confirm(string question)
        => JS.InvokeAsync<bool>("confirm", question);

    private void Panel(string value)
    {
        panel = value;
        CloseMenu();
    }
    private void Keyboard(KeyboardEventArgs e)
    {
        if (e.Key == "Escape")
        {
            Panel("");
            info = false;
        }
    }
    private void NewGroup()
    {
        groupName = "";
        description = "";
        Panel("create");
    }
    private void EditGroup()
    {
        if (!Owner)
            return;
        groupName = group!.Name;
        description = group.GroupDescription ?? "";
        inviteQuery = "";
        candidates = [];
        Panel("manage");
    }
    private Task SaveGroup()
        => Run(async sp =>
        {
            var groups = sp.GetRequiredService<IGroupService>();

            if (panel == "create")
            {
                var chatId = await groups.CreateGroupAsync(userId, groupName, description);

                Reset();

                selected = new()
                {
                    ChatId = chatId
                };

                info = true;
            }
            else if (Owner && selected != null)
                await groups.UpdateGroupChatAsync(new()
                {
                    ChatId = selected.ChatId,
                    GruopId = group!.GroupId,
                    OwnerId = userId,
                    Name = groupName,
                    Description = description
                });

            Panel("");
            await Refresh(sp);
        });

    private Task FindMembers()
        => Run(async sp => candidates = (
            (await sp.GetRequiredService<IUserService>()
                .SearchUsersAsync(inviteQuery)) ?? [])
            .Where(x => group?.GroupMembers
                .All(m => m.UserId != x.UserId) == true)
        .ToList());

    private Task Invite(SearchUserDto searchUserDto)
        => Run(async sp =>
        {
            if (!Owner || selected == null)
                return;

            await sp.GetRequiredService<IGroupService>()
                .AddUserToGroupByIdAsync(searchUserDto.UserId, selected.ChatId, userId);

            Updates.Notify(Audience().Append(searchUserDto.UserId));

            candidates.Remove(searchUserDto);

            await Refresh(sp);
        });
    private Task RemoveMember(GroupMemberDto groupMemberDto)
        => Run(async sp =>
        {
            if (!Owner || selected == null
                || !await Confirm($"Исключить {groupMemberDto.Name} из группы?"))
                return;

            await sp.GetRequiredService<IGroupService>()
                .DeleteUserByIdAsync(userId, selected.ChatId, groupMemberDto.UserId);

            Updates.Notify(Audience());

            await Refresh(sp);
        });

    private Task DeleteGroup()
        => Run(async sp =>
        {
            if (!Owner || selected == null
                || !await Confirm("Удалить группу и переписку для всех участников?"))
                return;
            await sp.GetRequiredService<IGroupService>()
                .DeleteGroupForEveryoneByIdAsync(userId, selected.ChatId);

            Updates.Notify(Audience());

            Reset();

            await Refresh(sp);
        });

    public void Dispose()
    {
        Updates.Remove(subscription);
        stop.Cancel();
    }
}
