using System.Collections.Generic;
using UnityEngine;

public class RocketPropellerComboPresenter : IActivationPresenter
{
    public float Present(SpecialActivationData data, float t, TurnPlayer player, List<(float, IViewCommand)> timeline)
    {
        if (data.Targets == null || data.Targets.Count == 0)
            return t;

        Vector3 origin = player.CellToWorld(data.X, data.Y);
        float flight = ActivationTiming.PropellerFlightMs / 1000f;
        var (tx, ty, _) = data.Targets[0];
        Vector3 targetPos = player.CellToWorld(tx, ty);
        Sprite sprite = player.VisualConfig.GetSprite(new SpecialPiece(0, PieceKind.Propeller));

        timeline.Add((t, new PropellerComboFlyViewCommand( origin, targetPos, player, flight)));

        RocketDirection direction = data.Direction ?? RocketDirection.Horizontal;
        var fly = new RocketFlyViewCommand(direction, tx, ty, player, ActivationTiming.RocketChargeMs / 1000f);
        timeline.Add((t + flight, fly));

        return t + flight + fly.Duration;
    }
}