# Ô ĂN QUAN 3D

## 1. Giới thiệu dự án

**Ô Ăn Quan 3D** là dự án xây dựng trò chơi dân gian Ô Ăn Quan dưới dạng không gian 3D bằng phần mềm Unity. Dự án hướng đến việc tái hiện trò chơi truyền thống Việt Nam trên nền tảng đồ họa 3D, giúp người chơi có trải nghiệm trực quan và sinh động hơn.

## 2. Công nghệ sử dụng

- **Game Engine:** Unity 6 (6000.3.26f1).
- **Ngôn ngữ lập trình:** C#.
- **Đồ họa:** 3D, Universal Render Pipeline (URP).
- **Input:** Unity Input System.

## 3. Cấu trúc dự án

```text
OAnQuan3D/
├── Assets/
│   ├── Scenes/
│   ├── Materials/
│   ├── Settings/
│   ├── Prefabs_OAnQuan/
│   ├── Scripts (C#)
│   └── Audio
├── Packages/
│   ├── manifest.json
│   └── packages-lock.json
├── ProjectSettings/
└── README.md
```

## 4. Các thành phần chính

- **GameManager.cs:** Thành phần quản lý trò chơi.
- **OAnQuanCamera3D.cs:** Xử lý camera trong không gian 3D.
- **OAnQuanHand3D.cs:** Xử lý đối tượng bàn tay 3D.
- **OAnQuanPrefabColorFixer.cs:** Hỗ trợ xử lý màu sắc prefab.
- **Prefabs:** Các mô hình và đối tượng 3D sử dụng trong trò chơi.
- **Materials:** Chất liệu và màu sắc cho các đối tượng.

## 5. Hướng dẫn mở dự án

1. Tải mã nguồn từ repository GitHub.
2. Giải nén dự án nếu tải dưới dạng ZIP.
3. Mở Unity Hub.
4. Chọn Add Project from Disk.
5. Chọn thư mục chứa `Assets`, `Packages` và `ProjectSettings`.
6. Mở dự án bằng Unity 6 phiên bản 6000.3.26f1.

## 6. Thông tin repository

- **Tên dự án:** Ô Ăn Quan 3D.
- **Loại dự án:** Game 3D.
- **Nền tảng phát triển:** Unity.
- **Ngôn ngữ:** C#.

## 7. Tác giả

Dự án được thực hiện phục vụ học tập và hoàn thành đồ án môn học Tương tác ảo.
