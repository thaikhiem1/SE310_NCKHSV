"""Smoke test API UC48 trên database local dùng riêng cho kiểm thử.

Tạo dữ liệu thông báo thật trong database kiểm thử; không dùng database nhóm/production.
Chạy sau migration + seed-notification-demo.sql; xem hướng dẫn gửi riêng bên ngoài gói code.
"""
import concurrent.futures
import json
import os
import uuid
import urllib.error
import urllib.request

BASE = os.environ.get('NOTIFICATION_TEST_API', 'http://localhost:5000/api/v1/notifications')
ADMIN = int(os.environ['NOTIFICATION_TEST_ADMIN_ID'])
STUDENT = int(os.environ['NOTIFICATION_TEST_STUDENT_ID'])
OTHER = int(os.environ['NOTIFICATION_TEST_OTHER_ID'])
TAG = 'TEST_' + uuid.uuid4().hex[:12].upper()
checks = 0


def request(method, path='', data=None, actor=ADMIN):
    headers = {'Content-Type': 'application/json'}
    if actor is not None:
        headers['X-Dev-User-Id'] = str(actor)
    req = urllib.request.Request(BASE + path, data=None if data is None else json.dumps(data).encode(),
                                 headers=headers, method=method)
    try:
        response = urllib.request.urlopen(req, timeout=30)
    except urllib.error.HTTPError as e:
        response = e
    body = response.read().decode()
    return response.code, json.loads(body) if body else None


def expect(label, code, method, path='', data=None, actor=ADMIN):
    global checks
    actual, body = request(method, path, data, actor)
    assert actual == code, f'{label}: expected {code}, received {actual}: {body}'
    checks += 1
    print(f'PASS {label}', flush=True)
    return body


expect('Reject anonymous inbox', 401, 'GET', actor=None)
expect('Reject non-admin template access', 403, 'GET', '/templates', actor=STUDENT)
expect('Reject unknown development user', 403, 'GET', actor=2147483600)
expect('Validate pagination', 400, 'GET', '?page=0')
expect('Validate channel enum', 400, 'GET', '?kenhGui=Invalid')
template = {'loaiThongBao': TAG, 'kenhGui': 'TrongHeThong', 'tieuDeMau': 'Đề tài {TenDeTai}',
            'noiDungMau': 'Chào {TenNguoiNhan}: {NoiDung}', 'bat': True}
created = expect('Create template', 201, 'POST', '/templates', template)
tid = created['maMau']
expect('Reject duplicate template', 409, 'POST', '/templates', template)
expect('Reject invalid placeholder', 400, 'POST', '/templates', {**template, 'loaiThongBao': TAG + '_BAD', 'tieuDeMau': '{Sai'})
expect('Reject whitespace title', 400, 'POST', '/templates', {**template, 'loaiThongBao': TAG + '_BAD', 'tieuDeMau': '   '})
expect('Get template detail', 200, 'GET', f'/templates/{tid}')
listing = expect('Lookup template by type and channel', 200, 'GET', f'/templates?loaiThongBao={TAG}&kenhGui=TrongHeThong')
assert listing['totalItems'] == 1
assert {'items', 'page', 'pageSize', 'totalItems', 'totalPages'}.issubset(listing)
assert listing['totalPages'] == 1
expect('Reject missing variables', 400, 'POST', f'/templates/{tid}/preview', {'bien': {}})
preview = expect('Render Unicode and plain text', 200, 'POST', f'/templates/{tid}/preview',
                 {'bien': {'TenDeTai': 'Nghiên cứu', 'TenNguoiNhan': 'Lê Thịnh', 'NoiDung': '<script>test</script>'}})
assert preview['tieuDe'] == 'Đề tài Nghiên cứu'
assert '<script>test</script>' in preview['noiDung']
send = {'maMau': tid, 'maNguoiNhan': [STUDENT, OTHER], 'maSuKien': TAG + ':one',
        'bien': {'TenDeTai': 'NCKH', 'NoiDung': 'Nội dung gốc'}}
expect('Reject missing recipient', 400, 'POST', '/templates/send', {**send, 'maNguoiNhan': [2147483600]})
sent = expect('Send to multiple users', 200, 'POST', '/templates/send', send)
assert len(sent) == 2 and all(x['trangThaiGui'] == 'DaGui' for x in sent)
mine = next(x['maThongBao'] for x in sent if x['maNguoiDung'] == STUDENT)
foreign = next(x['maThongBao'] for x in sent if x['maNguoiDung'] == OTHER)
again = expect('Idempotent repeated event', 200, 'POST', '/templates/send', send)
assert all(x['daTonTai'] for x in again)
expect('Reject reading another user notification', 404, 'GET', f'/{foreign}', actor=STUDENT)
expect('Reject updating another user notification', 404, 'PATCH', f'/{foreign}/read', {}, actor=STUDENT)
expect('Update template', 200, 'PUT', f'/templates/{tid}', {**template, 'noiDungMau': 'Đã thay đổi {NoiDung}'})
old = expect('Old notification remains a snapshot', 200, 'GET', f'/{mine}', actor=STUDENT)
assert 'Nội dung gốc' in old['noiDung'] and 'Đã thay đổi' not in old['noiDung']
expect('Retain used templates', 409, 'DELETE', f'/templates/{tid}')
expect('Disable template', 200, 'PUT', f'/templates/{tid}', {**template, 'bat': False})
expect('Block sending inactive template', 409, 'POST', '/templates/send', {**send, 'maSuKien': TAG + ':inactive'})
expect('Reactivate template', 200, 'PUT', f'/templates/{tid}', template)
expect('Count unread', 200, 'GET', '/unread-count', actor=STUDENT)
expect('Read one', 204, 'PATCH', f'/{mine}/read', {}, actor=STUDENT)
expect('Read one repeatedly', 204, 'PATCH', f'/{mine}/read', {}, actor=STUDENT)
expect('Read all', 200, 'PATCH', '/read-all', {}, actor=STUDENT)
empty = expect('Unread filter returns no rows', 200, 'GET', '?daDoc=false', actor=STUDENT)
assert empty['totalItems'] == 0
other_detail = expect('Other account read state unchanged', 200, 'GET', f'/{foreign}', actor=OTHER)
assert not other_detail['daDoc']
parallel = {**send, 'maNguoiNhan': [STUDENT], 'maSuKien': TAG + ':parallel'}
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as executor:
    responses = list(executor.map(lambda _: request('POST', '/templates/send', parallel), range(4)))
assert all(code == 200 for code, body in responses), responses
assert len({body[0]['maThongBao'] for _, body in responses}) == 1
assert sum(not body[0]['daTonTai'] for _, body in responses) == 1
checks += 1
print('PASS concurrent duplicate-event requests', flush=True)
for channel in ['Email', 'ZaloZNS']:
    mock = expect(f'Create {channel} template', 201, 'POST', '/templates', {**template, 'kenhGui': channel})
    result = expect(f'{channel} mock accepts rendered content', 200, 'POST', '/templates/send',
                    {**send, 'maMau': mock['maMau'], 'maNguoiNhan': [STUDENT]})
    assert result[0]['trangThaiGui'] == 'DaGui'
unused = expect('Create unused template', 201, 'POST', '/templates', {**template, 'loaiThongBao': TAG + '_DEL'})
expect('Delete unused template', 204, 'DELETE', f"/templates/{unused['maMau']}")
expect('Deleted template is absent', 404, 'GET', f"/templates/{unused['maMau']}")
inactive = expect('Create inactive template', 201, 'POST', '/templates', {**template, 'loaiThongBao': TAG + '_OFF', 'bat': False})
assert inactive['bat'] is False
expect('Inactive flag survives database roundtrip', 200, 'GET', f"/templates/{inactive['maMau']}")
expect('New inactive template cannot send', 409, 'POST', '/templates/send', {**send, 'maMau': inactive['maMau'], 'maSuKien': TAG + ':off'})
expect('Delete unused inactive template', 204, 'DELETE', f"/templates/{inactive['maMau']}")
print(f'ALL {checks} API CHECKS PASSED', flush=True)
