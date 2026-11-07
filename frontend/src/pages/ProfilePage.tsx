import React from 'react';

// Định nghĩa kiểu dữ liệu cho từng hàng thông tin
interface ProfileAttribute {
  id: string;
  property: string;
  value: string;
  permission: 'Chỉ đọc' | 'Cho sửa';
}

const ProfileInfo: React.FC = () => {
  // Dữ liệu mẫu dựa trên thiết kế
  const attributes: ProfileAttribute[] = [
    { id: '1', property: 'Họ tên', value: 'Nguyễn Văn A', permission: 'Chỉ đọc' },
    { id: '2', property: 'Email', value: 'nguyenvana@univ.edu.vn', permission: 'Cho sửa' },
    { id: '3', property: 'Đơn vị', value: 'Khoa CNTT', permission: 'Chỉ đọc' },
    { id: '4', property: 'Vai trò', value: 'Sinh viên', permission: 'Chỉ đọc' },
  ];

  return (
    <div className="min-h-screen bg-slate-50 p-6 font-sans">
      {/* Văn bản ghi chú phía trên */}
      <div className="mb-4 text-sm text-gray-500">
        Xem và cập nhật thông tin được phép sửa
      </div>

      {/* Container chính */}
      <div className="bg-white rounded-xl border border-gray-200 shadow-sm p-8 max-w-6xl">
        {/* Tiêu đề */}
        <h1 className="text-xl font-bold text-gray-900 mb-8">
          Thông tin cá nhân
        </h1>

        {/* Bảng thông tin */}
        <div className="w-full">
          {/* Header của bảng */}
          <div className="grid grid-cols-3 bg-slate-50 text-sm font-semibold text-gray-600 px-6 py-4 rounded-lg mb-2">
            <div>Thuộc tính</div>
            <div>Giá trị</div>
            <div>Quyền sửa</div>
          </div>

          {/* Các hàng dữ liệu */}
          <div className="flex flex-col">
            {attributes.map((attr, index) => (
              <div 
                key={attr.id} 
                className={`grid grid-cols-3 px-6 py-5 text-sm text-gray-800 ${
                  index !== attributes.length - 1 ? 'border-b border-gray-100' : ''
                }`}
              >
                <div className="font-normal">{attr.property}</div>
                <div>{attr.value}</div>
                <div className="text-gray-600">{attr.permission}</div>
              </div>
            ))}
          </div>
        </div>

        {/* Khu vực nút bấm */}
        <div className="mt-12 flex justify-end">
          <button className="bg-[#2557D6] hover:bg-blue-700 text-white font-semibold text-sm px-8 py-3 rounded-lg transition duration-200">
            LƯU THAY ĐỔI
          </button>
        </div>
      </div>
    </div>
  );
};

export default ProfileInfo;