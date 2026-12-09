# Y9 nâng cao — chứng minh CI hoạt động (đỏ → xanh)
1. `git switch -c test/ci-red-demo`
2. Cố tình làm sai 1 assert, ví dụ trong `SmokeTests.cs` đổi `"Swag Labs"` thành `"Swag Labz"`.
3. `git commit -am "test: co tinh lam sai de CI do"` → `git push -u origin test/ci-red-demo` → mở Pull Request.
4. Tab **Actions** → run đỏ → mở step *Run the complete suite…* → tìm dòng `Failed` / `Expected: "Swag Labz" But was: "Swag Labs"`.
   Chụp log vào `screenshots/ci-red.png`; tải artifact `test-results` để lấy ảnh chụp lỗi.
5. Sửa lại assert, `git commit -am "fix: khoi phuc assert tieu de"`, push → run xanh, chụp `screenshots/ci-green.png`.
6. Giải thích nguyên nhân trong báo cáo: assert so sánh title thực tế với giá trị sai nên NUnit báo `Expected/But was`.
