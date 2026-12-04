"""Thư viện dùng chung cho kịch bản demo: gọi API thật và truy vấn DB local. CHỈ CHẠY TRÊN DATABASE LOCAL/TEST."""
import io, json, os, subprocess, uuid, zipfile, urllib.request, urllib.error, datetime

BASE = os.environ.get("NCKH_API", "http://localhost:5190/api")
DB = os.environ.get("NCKH_DB", "nckh_management")
DB_USER = os.environ.get("NCKH_DB_USER", "postgres_user")
PASSWORD = "Pass@123"
ENV = dict(os.environ, MSYS_NO_PATHCONV="1")
tokens, ids, log = {}, {}, []


def sql(q):
    r = subprocess.run(["docker", "exec", "nckh-postgres", "psql", "-U", DB_USER, "-d", DB, "-At", "-F", "|", "-c", q],
                       capture_output=True, text=True, env=ENV, encoding="utf-8")
    if r.returncode != 0:
        raise RuntimeError(r.stderr)
    return [l for l in r.stdout.splitlines() if l and not l.startswith(("UPDATE", "INSERT", "DELETE"))]


def login(code):
    if code not in tokens:
        req = urllib.request.Request(BASE + "/auth/login", json.dumps({"idNumber": code, "password": PASSWORD}).encode(),
                                     {"Content-Type": "application/json"})
        d = json.load(urllib.request.urlopen(req))
        tokens[code], ids[code] = d["accessToken"], d["userId"]
    return tokens[code]


def uid(code):
    login(code)
    return ids[code]


def call(who, method, path, body=None, files=None, form=None, note=None, expect=None):
    headers = {"Authorization": "Bearer " + login(who)}
    data = None
    if files is not None or form is not None:
        boundary = uuid.uuid4().hex
        buf = io.BytesIO()
        for k, v in (form or {}).items():
            buf.write(f'--{boundary}\r\nContent-Disposition: form-data; name="{k}"\r\n\r\n{v}\r\n'.encode())
        for name, (fname, content, ctype) in (files or {}).items():
            buf.write(f'--{boundary}\r\nContent-Disposition: form-data; name="{name}"; filename="{fname}"\r\nContent-Type: {ctype}\r\n\r\n'.encode())
            buf.write(content + b"\r\n")
        buf.write(f"--{boundary}--\r\n".encode())
        data = buf.getvalue()
        headers["Content-Type"] = "multipart/form-data; boundary=" + boundary
    elif body is not None:
        data = json.dumps(body).encode()
        headers["Content-Type"] = "application/json"
    req = urllib.request.Request(BASE + path, data, headers, method=method)
    try:
        resp = urllib.request.urlopen(req)
        status, text = resp.status, resp.read().decode()
    except urllib.error.HTTPError as e:
        status, text = e.code, e.read().decode()
    try:
        payload = json.loads(text) if text else None
    except ValueError:
        payload = text
    log.append({"note": note, "who": who, "method": method, "path": "/api" + path, "status": status})
    if expect is not None and status not in (expect if isinstance(expect, (list, tuple, set)) else (expect,)):
        raise SystemExit(f"[LỖI] {note or ''} {who} {method} {path} -> {status}: {json.dumps(payload, ensure_ascii=False)[:600]}")
    return status, payload


def step(text):
    print("•", text, flush=True)


PDF = b"%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n2 0 obj<</Type/Pages/Kids[3 0 R]/Count 1>>endobj\n3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 200 200]>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF\n"
_zb = io.BytesIO()
with zipfile.ZipFile(_zb, "w") as _z:
    _z.writestr("README.md", "demo")
ZIP = _zb.getvalue()
NOW = datetime.datetime.now(datetime.timezone.utc)


def iso(days=0, hours=0):
    return (NOW.replace(hour=0, minute=0, second=0, microsecond=0) + datetime.timedelta(days=days, hours=hours)).strftime("%Y-%m-%dT%H:%M:%SZ")
