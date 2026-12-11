"""Apply companion modifiers to arena fighters and expedition movement/attacks."""
from pathlib import Path
import sys


def install(root):
    changes = [
        ('server.py', 'from live_combat_stats import giao_long_level,', 'from live_combat_stats import companion_bonuses, giao_long_level,', 1),
        ('server.py', 'normalPower=power,', "normalPower=power*(1+companion_bonuses(account).get('normalDamage',0)), moveBonus=companion_bonuses(account).get('moveSpeed',0),", 2),
        ('server.py', "shield=gear['openingShield'], ultimate=gear['ultimateDamage'],", "shield=gear['openingShield'], ultimate=gear['ultimateDamage'], normalDamageBonus=gear['normalDamageBonus'],", 1),
        ('expedition_world.py', '    if presence.get("jadeRay"):\n        return 1.45\n    return 1.4 if presence.get("ghostBoat") else 1.0', '    mount = 1.45 if presence.get("jadeRay") else 1.4 if presence.get("ghostBoat") else 1.0\n    return mount + presence.get("moveBonus", 0)', 1),
        ('expedition_world.py', 'selfJadeRay=own_peer.get', 'selfMoveBonus=own_peer.get("moveBonus",0), selfJadeRay=own_peer.get', 1),
        ('expedition_world.py', '        self_only = (sect, action)', """        if action == 0:
            from live_combat_stats import companion_bonuses
            power *= 1 + companion_bonuses(account).get('normalDamage', 0)
        self_only = (sect, action)""", 1),
    ]
    for name,old,new,count in changes:
        path = root / name
        source = path.read_text()
        if source.count(new) == count:
            continue
        if source.count(old) != count:
            raise ValueError(f'Unexpected {name}: {old}')
        source = source.replace(old,new)
        compile(source,name,'exec')
        path.write_text(source)


if __name__ == '__main__':
    install(Path(sys.argv[1]))
