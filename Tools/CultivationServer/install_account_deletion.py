"""Install the account deletion hooks into the deployed sect website entry point."""
from pathlib import Path
import sys


def install(path):
    source = path.read_text()
    post = '    def do_POST(self):\n'
    login = '            token = secrets.token_urlsafe(32)\n'
    claim = '                old_user = linked[0] if linked else None\n'
    start = '    ThreadingHTTPServer.request_queue_size = 256\n'
    hooks = [
        (post, post + """        if urlsplit(self.path).path == '/api/mobile/account-deletion':
            from account_deletion import handle
            if not login_limiter.allow(auth_client_ip(self.client_address[0],self.headers,TRUSTED_PROXY_IPS),'delete:'+self.session_token()[:48]):
                return self.reply(429,{'error':'Vui lòng thử lại sau 5 phút.'})
            return handle(self, DB, ORIGIN, password_hash)
"""),
        (login, """            if db.execute('SELECT 1 FROM pending_account_deletions WHERE username=?',(user,)).fetchone():
                return self.reply(403,{'error':'Tài khoản đang chờ xóa. Liên hệ hỗ trợ trong 30 ngày nếu cần khôi phục.'})
""" + login),
        (claim, claim + """                if db.execute('SELECT 1 FROM pending_account_deletions WHERE character=? OR username=?',(character,user)).fetchone():
                    return self.reply(409,{'error':'Tài khoản đang chờ xóa.'})
"""),
        (start, """    from account_deletion import start as start_account_deletion
    start_account_deletion(DB, os.environ['SECT_PROGRESS_DB'])
""" + start),
    ]
    for anchor,replacement in hooks:
        if replacement in source:
            continue
        if source.count(anchor) != 1:
            raise RuntimeError('Unexpected server layout for '+anchor.strip())
        source=source.replace(anchor,replacement)
    compile(source,str(path),'exec')
    if source!=path.read_text():
        import shutil
        temp=path.with_suffix('.deletion-install')
        shutil.copy2(path,temp)
        temp.write_text(source)
        temp.replace(path)


if __name__ == '__main__':
    install(Path(sys.argv[1]))
