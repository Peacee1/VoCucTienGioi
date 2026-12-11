"""Apply the Water Palace star rules to a staged sect-website release."""
from pathlib import Path
import sys


def replace_once(text, old, new):
    if new in text:
        return text
    if text.count(old) != 1:
        raise ValueError('Unexpected source: ' + old[:80])
    return text.replace(old,new)


def install(root):
    server = root / 'server.py'
    source = server.read_text()
    start = source.index("                        elif key == 'mountBox7':")
    end = source.index("                        elif key == 'mountBox6':",start)
    block = source[start:end]
    block = replace_once(block,"""                            if not missing:
                                raise UseError(409, 'Bạn đã sở hữu đủ bốn linh thú Thủy Phủ.')
                            piece = secrets.choice(missing)
                            items[piece] = 1""","""                            eligible = missing or [part for part in WATER_PALACE_PARTS if items.get(part, 0) < 5]
                            if not eligible:
                                raise UseError(409, 'Cả bốn linh thú Thủy Phủ đã đạt 5 sao.')
                            piece = secrets.choice(eligible)
                            before = items.get(piece, 0)
                            items[piece] = before + 1""")
    block = replace_once(block,'image=piece, receivedAt=time.time()', 'image=piece, stars=before+1, previousStars=before, upgrade=before>0, receivedAt=time.time()')
    stats = root / 'live_combat_stats.py'
    shop = root / 'shop.py'
    changes = {
        server: source[:start]+block+source[end:],
        stats: replace_once(stats.read_text(),'int(items.get(w, 0) > 0)','max(0, min(5, int(items.get(w, 0))))'),
        shop: replace_once(shop.read_text(),'Nhận một linh thú Thủy Phủ chưa sở hữu. Thu thập đủ bốn linh thú để cưỡi Ngọc Hải Diêu.', 'Ưu tiên linh thú Thủy Phủ chưa sở hữu. Đủ bộ sẽ tăng 1 sao ngẫu nhiên, tối đa 5 sao mỗi linh thú. Đủ bốn loài để cưỡi Ngọc Hải Diêu.'),
    }
    for path,text in changes.items():
        compile(text,str(path),'exec')
    for path,text in changes.items():
        if text!=path.read_text():
            path.write_text(text)


if __name__ == '__main__':
    install(Path(sys.argv[1]))
