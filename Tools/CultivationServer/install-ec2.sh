#!/usr/bin/env bash
set -euo pipefail
dir="$HOME/cultivation-server"
chmod 700 "$dir"
chmod 600 "$dir/service.env"
cat > "$dir/cultivation-progress.service" <<'EOF'
[Unit]
Description=Linh Khe and Huyet Khe cultivation progress
After=network.target

[Service]
User=ec2-user
WorkingDirectory=/home/ec2-user/cultivation-server
EnvironmentFile=/home/ec2-user/cultivation-server/service.env
ExecStart=/usr/bin/python3 /home/ec2-user/cultivation-server/server.py --db /home/ec2-user/cultivation-server/progress.sqlite3
Restart=on-failure
UMask=0077
NoNewPrivileges=true

[Install]
WantedBy=multi-user.target
EOF
sudo install -m 644 "$dir/cultivation-progress.service" /etc/systemd/system/cultivation-progress.service
sudo systemctl daemon-reload
sudo systemctl enable --now cultivation-progress.service
config=/etc/nginx/conf.d/quanlychitieu.conf
backup="$dir/quanlychitieu.conf.before-cultivation"
if ! grep -q 'location \^~ /cultivation-progress/' "$config"; then
    sudo cp -n "$config" "$backup"
    sudo python3 - "$config" <<'PY'
import sys
from pathlib import Path
p = Path(sys.argv[1])
s = p.read_text()
anchor = "server_name peacee1.io.vn www.peacee1.io.vn;"
pos = s.index(anchor) + len(anchor)
start = s.rfind("server {", 0, pos)
assert "443 ssl" in s[start:pos]
s = s[:pos] + """
    location ^~ /cultivation-progress/ {
        client_max_body_size 8m;
        proxy_pass http://127.0.0.1:21216/;
    }
""" + s[pos:]
p.write_text(s)
PY
    if ! sudo nginx -t; then
        sudo cp "$backup" "$config"
        exit 1
    fi
    sudo systemctl reload nginx
fi
sudo systemctl is-active cultivation-progress.service

