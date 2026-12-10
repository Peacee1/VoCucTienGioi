from pathlib import Path
import argparse, shutil
parser=argparse.ArgumentParser(description="Export canonical web artwork to website publishing directory")
parser.add_argument("destination",type=Path)
args=parser.parse_args()
source=Path(__file__).resolve().parents[1]/"Assets"/"Resources"/"Web"
for src,dst in [("Portraits","portraits"),("SourceAssets","artwork")]:
 for p in (source/src).rglob("*"):
  if p.is_file() and p.suffix!=".meta":
   target=args.destination/dst/p.relative_to(source/src)
   target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,target)
print("Export complete")
