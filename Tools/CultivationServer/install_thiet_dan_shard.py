"""Register the Thiet Dan fragment as a deliverable mail attachment."""
from pathlib import Path
import sys


def install(root):
    path=root/'mail_store.py'
    source=path.read_text()
    marker="'shardHuyenMinhLinhQuy',"
    updated=marker+"'shardThietDan',"
    if updated in source:
        return
    if source.count(marker)!=1:
        raise ValueError('Unexpected mail item registry')
    source=source.replace(marker,updated)
    compile(source,str(path),'exec')
    path.write_text(source)


if __name__=='__main__':
    install(Path(sys.argv[1]))
