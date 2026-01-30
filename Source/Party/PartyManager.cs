using RPG.Characters;
using RPG.Core;
using RPG.GlobalEvents;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Party;

internal class PartyManager
{
    public IReadOnlyList<ActorData> Actors => _actors;
    private readonly List<ActorData> _actors;

    public PartyManager()
    {
        _actors = [];
#if DEBUG
        if (CommandLine.TryGetValue(Args.StartupActors, out var value))
        {
            var members = value.Split(',', StringSplitOptions.RemoveEmptyEntries);

            foreach (var member in members)
            {
                if (!Enum.TryParse(member, out ActorIds actor))
                {
                    continue;
                }

                AddActor(actor);
            }
        }

        if (CommandLine.IsSet(Args.AllSkills))
        {
            foreach (var actor in _actors)
            {
                actor.Skills?.DebugActivate();
            }
        }
#endif
    }

    public bool TryGetActor(ActorIds id, [NotNullWhen(returnValue: true)] out ActorData? actor)
    {
        for (int i = 0; i < _actors.Count; ++i)
        {
            if (_actors[i].Id == id)
            {
                actor = _actors[i];
                return true;
            }
        }

        actor = null;
        return false;
    }

    public bool TryGetActor(int index, [NotNullWhen(returnValue: true)] out ActorData? actor)
    {
        if (index >= _actors.Count)
        {
            actor = null;
            return false;
        }

        actor = _actors[index];
        return true;
    }

    public ActorData AddActor(ActorIds id)
    {
        if (TryGetActor(id, out var data))
        {
            Log.Line(LogChannel.PartyManager, $"AddActor - actor already existed for id: {id}");
            return data;
        }

        data = AssetManager.CreateActorData(id, AssetRequestSources.Game);
        data.Init();

        _actors.Add(data);
        Events.ActorSlotChanged.Send(data, true);

        return data;
    }

    public bool RemoveActor(ActorIds id)
    {
        for (int i = 0; i < _actors.Count; ++i)
        {
            if (_actors[i].Id != id)
            {
                continue;
            }

            Events.ActorSlotChanged.Send(_actors[i], false);
            _actors.RemoveAt(i);

            return true;
        }

        return false;
    }

    public void RestoreAll()
    {
        for (int i = 0; i < _actors.Count; ++i)
        {
            _actors[i].Init();
        }
    }
}
