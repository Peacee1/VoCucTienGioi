"""Install mount chest merging and explicit ride selection on a staged release."""
from pathlib import Path
import sys


def install(root):
    path = root / 'server.py'
    source = path.read_text()
    edits = [
        ('ride/(?:jadeRay|default)', 'ride/(?:jadeRay|default|lotus|none)'),
        ('boat=all(items.get(k,0)>0 for k in GHOST_BOAT_PARTS)', "boat=lotus_selected(inventory)"),
        ('def expedition_ride(db, account):', """def lotus_selected(bag):
    return bag.get('expeditionRide') not in ('none', 'jadeRay') and all(
        bag.get('items', {}).get(k, 0) > 0 for k in GHOST_BOAT_PARTS)

def expedition_ride(db, account):"""),
        ("return ray or all(bag.get('items',{}).get(k,0)>0 for k in GHOST_BOAT_PARTS), ray",
         'return ray or lotus_selected(bag), ray'),
        ("                bag['expeditionRide'] = key", """                if key == 'lotus' and not all(items.get(k,0)>0 for k in GHOST_BOAT_PARTS):
                    return self.reply(409, {'error':'Cần đủ 4 mảnh Tử Liên Đài.'})
                bag['expeditionRide'] = key"""),
        ("result={'items':dict(box_inventory(player,items),jadeRayRiding=", "result={'items':dict(box_inventory(player,items),rideDisabled=int(bag.get('expeditionRide')=='none'),jadeRayRiding="),
        ("|discard/(?:armor-", "|merge-mount/(?:mount|alienMount|mountBox[3-6])|discard/(?:armor-"),
        ('9999 if action.startswith("use/")','9999 if action.startswith(("use/","merge-mount/"))'),
        ("('use/','armor/merge/','gem/merge/')", "('use/','merge-mount/','armor/merge/','gem/merge/')"),
        ("using_item=action.startswith(('use/','discard/'))","using_item=action.startswith(('use/','discard/','merge-mount/'))"),
        ("            if verb=='discard':", """            if verb=='merge-mount':
                tiers=('mount','alienMount','mountBox3','mountBox4','mountBox5','mountBox6','mountBox7')
                cost=quantity*2
                if key not in tiers[:-1] or items.get(key,0)<cost:
                    return self.reply(409, {'error':'Không đủ hòm tọa kỵ để ghép.'})
                target=tiers[tiers.index(key)+1]
                items[key]-=cost
                del item_ids[key][:cost]
                items[target]=items.get(target,0)+quantity
            if verb=='discard':"""),
    ]
    for old,new in edits:
        if new in source:
            continue
        if source.count(old)!=1:
            raise ValueError('Unexpected server source: '+old)
        source=source.replace(old,new)
    compile(source,str(path),'exec')
    path.write_text(source)


if __name__=='__main__':
    install(Path(sys.argv[1]))

