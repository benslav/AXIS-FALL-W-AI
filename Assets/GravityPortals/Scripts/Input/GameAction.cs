namespace GravityPortals
{
    /// <summary>Everything a player can bind a key or button to (see <see cref="Controls"/>). Saved by name, so
    /// renaming one forgets players' bindings for it; the order doesn't matter.</summary>
    public enum GameAction
    {
        Forward, Back, Left, Right, Jump, Sprint, Crouch, Grapple,
        Fire, Aim, Reload, Grenade, Rifle, Launcher, Sniper, NextWeapon, PreviousWeapon,
        Scores, Respawn, ShowFps, BackToStart,
        Count,
    }
}
