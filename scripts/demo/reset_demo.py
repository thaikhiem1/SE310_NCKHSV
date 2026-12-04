"""Xóa database local và dựng lại bộ demo hoàn chỉnh (đăng ký → xếp lịch bảo vệ) bằng một lệnh.
CHỈ CHẠY TRÊN DATABASE LOCAL/TEST. Chạy từ thư mục gốc repo:  python scripts/demo/reset_demo.py --yes
Cần: Docker container nckh-postgres đang chạy, dotnet SDK, dotnet-ef, python 3. Xem scripts/demo/README.md."""
import datetime, os, re, subprocess, sys, time, urllib.request, urllib.error

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
API_DIR = os.path.join(ROOT, "backend", "NckhManagement.Api")
ENV = dict(os.environ, MSYS_NO_PATHCONV="1", PYTHONIOENCODING="utf-8")
PORT = os.environ.get("NCKH_DEMO_PORT", "5190")


def read_env():
    out = {}
    for line in open(os.path.join(ROOT, "backend", ".env"), encoding="utf-8"):
        m = re.match(r"^([A-Za-z_][A-Za-z0-9_]*)=(.*)$", line.strip())
        if m:
            out[m.group(1)] = m.group(2)
    return out


cfg = read_env()
DB, USER, PWD, HOST, DBPORT = cfg["POSTGRES_DB"], cfg["POSTGRES_USER"], cfg["POSTGRES_PASSWORD"], cfg.get("DB_HOST", "localhost"), cfg.get("POSTGRES_PORT", "5432")


def run(cmd, **kw):
    r = subprocess.run(cmd, env=kw.pop("env", ENV), capture_output=True, text=True, encoding="utf-8", **kw)
    if r.returncode != 0:
        sys.exit(f"[LỖI] {' '.join(cmd[:6])}...\n{r.stdout[-1500:]}\n{r.stderr[-1500:]}")
    return r.stdout


def psql(db, *args):
    return run(["docker", "exec", "nckh-postgres", "psql", "-U", USER, "-d", db, "-v", "ON_ERROR_STOP=1", *args])


def seed(name):
    path = os.path.join(ROOT, "scripts", name).replace("\\", "/")
    run(["docker", "cp", path, f"nckh-postgres:/tmp/{name}"])
    psql(DB, "-q", "-f", f"/tmp/{name}")
    print("  seed", name, flush=True)


if "--yes" not in sys.argv:
    sys.exit(f"Lệnh này XÓA database '{DB}' rồi dựng lại. Chạy lại với --yes để xác nhận.")

backup_dir = os.path.join(os.path.expanduser("~"), "nckh-db-backups")
os.makedirs(backup_dir, exist_ok=True)
backup = os.path.join(backup_dir, f"{DB}_{datetime.datetime.now():%Y%m%d_%H%M%S}.dump")
print("1. Sao lưu →", backup, flush=True)
with open(backup, "wb") as f:
    subprocess.run(["docker", "exec", "nckh-postgres", "pg_dump", "-U", USER, "-Fc", DB], stdout=f, check=True, env=ENV)

print("2. Xóa và tạo lại database", flush=True)
psql("postgres", "-c", f'DROP DATABASE IF EXISTS "{DB}" WITH (FORCE)')
psql("postgres", "-c", f'CREATE DATABASE "{DB}"')

print("3. Áp migration", flush=True)
conn = f"Host={HOST};Port={DBPORT};Database={DB};Username={USER};Password={PWD}"
run(["dotnet", "ef", "database", "update", "--project", API_DIR, "--connection", conn], cwd=ROOT)

print("4. Nạp seed nền và lớp demo", flush=True)
for s in ("seed_2452_demo.sql", "seed_2452_demo_data.sql", "seed_demo_hoan_chinh.sql"):
    seed(s)

print("5. Chạy API tạm và kịch bản", flush=True)
api_env = dict(ENV, ASPNETCORE_URLS=f"http://localhost:{PORT}", Storage__Bucket="nckh-files-demo")
api = subprocess.Popen(["dotnet", "run", "--no-launch-profile"], cwd=API_DIR, env=api_env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
try:
    for _ in range(90):
        try:
            urllib.request.urlopen(f"http://localhost:{PORT}/api/auth/login", timeout=2)
        except urllib.error.HTTPError:
            break
        except Exception:
            time.sleep(2)
    else:
        sys.exit("[LỖI] API không khởi động được.")
    r = subprocess.run([sys.executable, os.path.join(ROOT, "scripts", "demo", "demo_driver.py")], env=dict(ENV, NCKH_API=f"http://localhost:{PORT}/api", NCKH_DB=DB, NCKH_DB_USER=USER), cwd=os.path.dirname(__file__))
    if r.returncode != 0:
        sys.exit("[LỖI] Kịch bản demo dừng giữa chừng (xem thông báo ở trên).")
finally:
    subprocess.run(["taskkill", "/PID", str(api.pid), "/T", "/F"], capture_output=True)
print("Xong. Tài khoản mật khẩu mặc định: Pass@123 (xem scripts/demo/README.md).")
