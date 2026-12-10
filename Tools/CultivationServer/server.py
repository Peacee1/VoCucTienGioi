"""Shared cultivation progress service. Run behind HTTPS or on a private VPN."""
import argparse
import hmac
import json
import os
import sqlite3
from contextlib import closing
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer


def key(profile):
    return profile["userId"].strip().casefold()


def progression(profile):
    return (profile.get("realm", 0), profile.get("stage", 0), profile.get("cultivation", 0))


def mount_ratings(profile):
    stars = profile.get("mountStars")
    if not isinstance(stars, list) or len(stars) != 4:
        stars = [0] * 4
    legacy_mount = profile.get("mountId", 0)
    return [max(int(legacy_mount == index + 1), min(5, value) if type(value) is int else 0)
            for index, value in enumerate(stars)]


def sync(db, sect, data):
    with closing(sqlite3.connect(db, timeout=10)) as con, con:
        con.execute("BEGIN IMMEDIATE")
        con.execute("""CREATE TABLE IF NOT EXISTS saves
                       (sect TEXT PRIMARY KEY, payload TEXT NOT NULL)""")
        con.execute("""CREATE TABLE IF NOT EXISTS departures
                       (account TEXT PRIMARY KEY, payload TEXT NOT NULL)""")
        saves = {name: json.loads(body) for name, body in con.execute("SELECT * FROM saves")}
        transfers = {account: json.loads(body) for account, body in con.execute("SELECT * FROM departures")}
        states = {
            name: {key(p): p for p in saves.get(name, {}).get("disciples", [])}
            for name in ("linhkhe", "huyetkhe")
        }
        con.execute("""CREATE TABLE IF NOT EXISTS membership_notices
                       (event TEXT PRIMARY KEY, source TEXT NOT NULL, payload TEXT NOT NULL)""")
        con.execute("CREATE TABLE IF NOT EXISTS retired_tiktok (account TEXT PRIMARY KEY, owner TEXT NOT NULL)")
        retired = {row[0] for row in con.execute("SELECT account FROM retired_tiktok")}
        current = states[sect]
        other_sect = "huyetkhe" if sect == "linhkhe" else "linhkhe"
        other = states[other_sect]
        admissions = {key(profile): profile for profile in data.get("admissions", [])}
        for profile in data.get("disciples", []):
            account = key(profile)
            if not account or account in retired or account.startswith("simulation:"):
                continue
            if account in other:
                continue
            previous = current.get(account)
            if previous and profile.get("joinedAt", 0) != previous.get("joinedAt", 0):
                continue
            profile["joinedAt"] = (previous or {}).get("joinedAt", 0)
            appearance = profile.get("appearance", (previous or {}).get("appearance", 0))
            if type(appearance) is not int or not 0 <= appearance <= 3:
                raise ValueError("appearance must be a sprite index from 0 to 3")
            profile["appearance"] = appearance
            mount = profile.get("mountId", 0)
            if type(mount) is not int or not 0 <= mount <= 4:
                raise ValueError("mountId must be between 0 and 4")
            profile["mountId"] = mount or (previous or {}).get("mountId", 0)
            old = previous or {}
            incoming_stars = mount_ratings(profile)
            previous_stars = mount_ratings(old)
            profile["mountStars"] = [max(new, saved) for new, saved in zip(incoming_stars, previous_stars)]
            if previous and progression(previous) > progression(profile):
                for field in ("realm", "stage", "cultivation"):
                    profile[field] = previous.get(field, 0)
            if previous and previous.get("positionRevision", 0) > profile.get("positionRevision", 0):
                for field in ("position", "innerSect", "positionRevision"):
                    profile[field] = previous.get(field, 0)
            if previous and previous.get("wingRevision", 0) > profile.get("wingRevision", 0):
                profile["wingId"] = previous.get("wingId", 0)
                profile["wingRevision"] = previous["wingRevision"]
            if previous and "wingStars" in previous:
                profile["wingStars"] = previous["wingStars"]
            current[account] = profile

        for account, requested in admissions.items():
            joined = requested.get("joinedAt")
            if not account or account in retired or account.startswith("simulation:") or type(joined) is not int or joined <= 0:
                continue
            if account in current:
                continue
            old = other.get(account)
            if old and joined <= old.get("joinedAt", 0):
                continue
            if old:
                other.pop(account)
                event = f"{account}:{sect}:{joined}"
                notice = {
                    "eventId": event, "userId": old["userId"],
                    "displayName": old.get("displayName", old["userId"]),
                    "position": old.get("position", 0), "innerSect": old.get("innerSect", False),
                    "destination": sect,
                }
                con.execute("INSERT OR IGNORE INTO membership_notices VALUES (?, ?, ?)",
                            (event, other_sect, json.dumps(notice)))
                if other_sect == "linhkhe":
                    transfers[account] = notice
                    con.execute("INSERT OR REPLACE INTO departures VALUES (?, ?)", (account, json.dumps(notice)))
                requested = dict(old, displayName=requested.get("displayName", old.get("displayName")),
                                 position=0, innerSect=False, giftBoostSeconds=0)
            appearance = requested.get("appearance", 0)
            if type(appearance) is not int or not 0 <= appearance <= 3:
                raise ValueError("appearance must be a sprite index from 0 to 3")
            requested["appearance"] = appearance
            requested["joinedAt"] = joined
            current[account] = requested

        for name, profiles in states.items():
            previous = saves.get(name, {})
            receipts = previous.get("processedGiftIds", [])
            if name == sect:
                receipts = list(dict.fromkeys(receipts + data.get("processedGiftIds", [])))[-10000:]
            result = {"version": 2, "disciples": list(profiles.values()), "processedGiftIds": receipts}
            con.execute("INSERT OR REPLACE INTO saves VALUES (?, ?)", (name, json.dumps(result)))
            if name == sect:
                response = result
        response["departures"] = list(transfers.values())
        response["membershipDepartures"] = [
            json.loads(body) for (body,) in con.execute(
                "SELECT payload FROM membership_notices WHERE source = ?", (sect,))
        ]
        return response


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=21216)
    parser.add_argument("--db", default="cultivation.sqlite3")
    args = parser.parse_args()
    token = os.environ.get("CULTIVATION_SERVER_TOKEN")
    if not token:
        parser.error("Set CULTIVATION_SERVER_TOKEN before starting the service.")

    class Handler(BaseHTTPRequestHandler):
        def do_POST(self):
            sect = {"/sync/linhkhe": "linhkhe", "/sync/huyetkhe": "huyetkhe"}.get(self.path)
            if sect is None:
                self.send_error(404)
                return
            if not hmac.compare_digest(self.headers.get("Authorization", "").encode(),
                                       ("Bearer " + token).encode()):
                self.send_error(401)
                return
            try:
                length = int(self.headers.get("Content-Length", "0"))
                if not 0 < length <= 8_000_000:
                    self.send_error(413)
                    return
                self.connection.settimeout(15)
                data = json.loads(self.rfile.read(length))
                result = sync(args.db, sect, data)
                body = json.dumps(result, ensure_ascii=False).encode("utf-8")
            except (ValueError, TypeError, KeyError, AttributeError):
                self.send_error(400)
                return
            except (sqlite3.Error, TimeoutError):
                self.send_error(503)
                return
            self.send_response(200)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)

    server = ThreadingHTTPServer((args.host, args.port), Handler)
    print(f"Cultivation server listening on {args.host}:{args.port}", flush=True)
    server.serve_forever()


if __name__ == "__main__":
    main()

