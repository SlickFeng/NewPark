# ParkPay 项目工作规则

本文件是项目唯一的规则与记忆来源，适用于本解决方案（`G:\Work\Park\NewPark`）下的所有工程。`CLAUDE.md` 只引用本文件，不另写规则。上级目录 `G:\Work\Park` 中的旧 ParkPay、ParkPay.Admin.Api、ParkPay.Admin.Web 及其文档已迁入本目录，仅作历史备份，不再修改。涉及业务改动时先读 [业务规则与验收清单](BUSINESS_RULES.md)。用户后续明确调整规则时，同步更新相应文档。

## 开发与交付

- 仅在本机调试。常规开发、构建和验证连续完成，不逐项重复确认。本机预览不代表获准发布生产、改写真实车场数据、发起扣款、退款或开票。
- 每次完成代码或界面改动后，在解决方案根目录用 PowerShell（5.1 或 7）运行 `./Start-Preview.ps1`。检查管理端、管理 API、缴费端及本次改动功能。失败时排查并复测，不把构建通过当作业务验证通过。
- 验证后保持服务运行，在答复中提供 [运营端](http://localhost:5176/) 和 [缴费端](http://localhost:49838/)。无法启动时明确说明原因及未验证项。
- 不得将连接密码写入 C# 代码或脚本。连接串写在站点工程目录下的 connectionStrings.config（由 Web.config 的 connectionStrings 引用，已被 .gitignore 排除，随站点发布）。文档、测试样例、日志和答复不得包含真实密码、私钥、令牌或完整生产连接串。

## 解决方案结构

| 路径 | 说明 |
| --- | --- |
| `ParkPay.sln` | 解决方案，含缴费端、管理 API 和离线测试 FeeChecks（不参与默认构建）。 |
| `Directory.Build.props` | 公共构建设置：.NET Framework 4.5、C# 5。 |
| `ParkPay/` | 缴费端（MVC 5 + Razor）。代码分 `Controllers/`、`Services/`、`Data/`，工程目录即网站根目录。 |
| `ParkPay.Admin.Api/` | 管理 API。代码分 `Controllers/`、`Services/`，工程目录即网站根目录。 |
| `ParkPay.Admin.Web/` | 运营前端（React + Arco + Vite），源码在 `src/`，不在 sln 中，用 npm 构建。 |
| `tests/ParkPay.FeeChecks/` | 缴费端离线核对（旧版计费、月卡、诺诺、域名识别），不部署。 |
| `tests/ParkPay.Admin.Api/` | 管理 API 本机测试及预览辅助脚本。 |
| `Database/` | 全部数据库脚本：`SqlServer/` 为当前云端脚本，`Generated/` 为生成的敏感数据脚本（不入库），`Legacy-MySql/` 为历史脚本。 |
| `Shared/` | 缴费端与管理 API 共用的源文件（如参数加密 SecretBox.cs），两个工程以链接方式编译，不单独部署。 |
| `lib/NuonuoSDK.dll` | 诺诺开票 SDK，原样引用。 |
| `Start-Preview.ps1` | 本机构建、启动和验收脚本。 |

旧部署（`G:\Work\Park\旧部署`）含旧凭据，不复制进本仓库，只读参考。`tests/ParkPay.FeeChecks/ExtractFees.ps1` 默认读取该目录，可用 `-LegacyRoot` 或 `PARK_LEGACY_ROOT` 指定。

## 架构和技术边界

- 生产环境为 Windows Server 2012、IIS、SQL Server 2008 R2，不能以升级服务器、运行时或数据库为前提。所有 C# 项目目标框架固定为 .NET Framework 4.5。
- 开发工具为 Visual Studio 2017。C# 工程保持 VS2017 可直接打开的经典 csproj 格式（缴费端、管理 API 为 Web 应用项目，F5 用 IIS Express 49838、49837），不得改为 SDK 风格项目；命令行构建用 VS2017 自带的 MSBuild。
- 管理端前后端分离，独立于车场端。三个工程分别构建、分别部署，发布目录互不混用。
  - `ParkPay.Admin.Web` 使用 React、Arco Design、Vite。运营界面参考 `G:\Work\VAVCC\apps\operations-admin` 的布局、配色、导航、表格和表单。
  - `ParkPay.Admin.Api` 提供 JSON 接口，负责登录、权限、配置和报表。不得把管理功能放回缴费网站。
  - `ParkPay` 使用 ASP.NET MVC 5 和 Razor，面向微信、支付宝扫码用户。多车场共用一套缴费程序。
- 所有新增或改写代码禁止创建或调用存储过程。业务规则用 C#，数据库操作用参数化 SQL，涉及多步写入使用事务。旧过程名只作业务核对线索。
- 自 2026-12-14 起本机 MySQL 停用，开发与预览统一使用云端 SQL Server 2008 R2：运营库 `parkmanage`，车场测试库 `winplus20`。连接串由用户写在 `ParkPay/connectionStrings.config` 和 `ParkPay.Admin.Api/connectionStrings.config`，名称为 PARK_MANAGE_DB 和 PARK_DB_ 加车场编码；配置中没有时回退到同名环境变量。真实连接文件不提交到 git，仓库只保留 connectionStrings.example.config。管理库与车场库分开。每场仍可独立选择 SQL Server 或 MySQL。SQL Server 分支须兼容 2008 R2，避免 OFFSET/FETCH 等较新语法。
- 不得直接连接数据库建表、改表或写入迁移数据。所有建表、改表和数据迁移一律写成脚本，必须放在解决方案根目录 `Database/` 下（当前脚本在 `Database/SqlServer/`，按编号命名），并加入 `ParkPay.sln` 的 Database 文件夹、登记在 `Database/README.md`，交由用户执行。生成的脚本同样输出到 `Database/Generated/`，不得放在 NewPark 以外。

## 不得破坏的业务约束

- 保留原二级域名、二维码路径和参数。每场独立数据库、独立商户、直接收款。域名无法识别时不得回退到其他车场。
- 负责人账号固定绑定一个停车场，服务端逐次校验数据范围。仅获授权的平台运营人员可在单场详情和编辑中查看完整连接串。
- 保留车牌和卡号缴费、月卡续费、四种支付渠道、东雅轩电子发票。直接引用 `NuonuoSDK.dll`，不反编译该 SDK。广告采用广告联盟，不得阻断支付或离场。
- 真实计费、支付、入账、开票及广告接入的完成度按实际验证结果记录。不能将模拟预览、已有管理页面或测试连接成功解释为生产业务可用。
