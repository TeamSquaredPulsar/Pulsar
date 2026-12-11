namespace Pulsar.Weapons.Strategies
{
/// <summary>
///     Represents a LazerWeapon which shoots a LazerBeam.
///     @author Alfredo Luzardo
///     @version 1.0
/// </summary>
public class LazerWeapon : ManualWeapon
{
    private LazerBeam _beam;

    protected override void Awake()
    {
        base.Awake();
        _beam = GetComponent<LazerBeam>();
        _beam.Overheated += StartCooldown;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        _beam.Overheated -= StartCooldown;
    }

    public override void Fire()
    {
        if (!CanFire)
        {
            return;
        }

        _beam.Hold();
    }
}
}
