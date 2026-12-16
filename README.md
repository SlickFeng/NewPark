# NewPark · 停车场大一统

广州多停车场统一缴费与运营管理。开发规则见 [AGENTS.md](AGENTS.md)，业务规则与验收清单见 [BUSINESS_RULES.md](BUSINESS_RULES.md)。

## 工程

| 工程 | 说明 | 文档 |
| --- | --- | --- |
| ParkPay | 扫码缴费端，ASP.NET MVC 5，.NET Framework 4.5 | [README](ParkPay/README.md) |
| ParkPay.Admin.Api | 运营管理 JSON 接口，.NET Framework 4.5 | [README](ParkPay.Admin.Api/README.md) · [数据库脚本](Database/README.md) |
| ParkPay.Admin.Web | 运营前端，React + Arco Design + Vite | [README](ParkPay.Admin.Web/README.md) |
| tests | 离线核对 FeeChecks 与管理 API 本机测试脚本，不部署 | [缴费端核对](ParkPay/README.md) · [API 测试](ParkPay.Admin.Api/README.md) |

## 本机开发

用 Visual Studio 2017 打开 `ParkPay.sln`：缴费端、管理 API 为 Web 应用项目，设为启动项目后按 F5 即用 IIS Express 运行（49838、49837）。运营前端不在解决方案中，用 npm 运行。

运营库 parkmanage 与车场测试库 winplus20 均在云端 SQL Server 2008 R2，连接串写在 `ParkPay/connectionStrings.config`（PARK_MANAGE_DB）和 `ParkPay.Admin.Api/connectionStrings.config`（PARK_MANAGE_DB、PARK_DB_winplus20），把“填写…”换成实际值即可。这两个文件不提交到 git，发布时随 Web.config 一起复制。Windows PowerShell 5.1 和 PowerShell 7 均可运行。

```powershell
npm --prefix ParkPay.Admin.Web ci           # 首次安装前端依赖
./Start-Preview.ps1                         # 构建调试版、启动并验收；提示输入云端连接串
```

预览地址：运营端 http://localhost:5176/ ，缴费端 http://localhost:49838/ 。缴费端加 `?host=域名` 可模拟扫描已绑定域名的二维码。

三个工程分别构建、分别发布，发布目录互不混用。
