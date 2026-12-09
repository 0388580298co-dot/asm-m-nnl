# Y8 — Git: nhánh, Pull Request, xung đột

## Quy ước
- `main` luôn chạy được (CI xanh). Mỗi tính năng làm trên nhánh riêng `feature/<tên>` rồi mở Pull Request.
- Commit theo Conventional Commits: `feat:`, `fix:`, `test:`, `docs:`, `ci:`, `chore:`, `refactor:`.

## Đã có
- Nhánh `feature/checkout-flow` → Pull Request #1 đã merge vào `main` (xem `docs/ASSIGNMENT-REPORT.md`).

## Mô phỏng & giải quyết xung đột (nâng cao) — làm thật và chụp ảnh
```bash
git switch main && git pull
git switch -c feature/conflict-a
# sửa dòng "TimeoutSeconds" trong appsettings.json thành 15, commit
git commit -am "chore: tang timeout len 15s"
git switch main && git switch -c feature/conflict-b
# sửa CÙNG dòng thành 20, commit
git commit -am "chore: tang timeout len 20s"
git switch main && git merge feature/conflict-a          # OK (fast-forward)
git merge feature/conflict-b                             # CONFLICT trong appsettings.json
```
Cách xử lý: mở file, thấy `<<<<<<<` / `=======` / `>>>>>>>`; chọn giá trị đúng (vd 15), xoá các dấu hiệu,
`dotnet test` lại cho xanh, rồi `git add appsettings.json && git commit` (merge commit). Mô tả 2–3 câu vào báo cáo
và chụp màn hình quá trình.

## Lưu ý
Nhánh `origin/feature/shopmaster-dotnet1` thuộc bài tập khác (ASP.NET ShopMaster), KHÔNG liên quan assignment này.
Không merge vào `main`; nên xoá nhánh đó khỏi repo nộp bài (`git push origin --delete feature/shopmaster-dotnet1`).
