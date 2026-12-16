# ParkPay 管理 API

独立的 .NET Framework 4.5 工程，使用 MVC 5 的 JsonResult。历史流水通过 GET /reports/pay、/reports/card、/reports/invoice 读取，支持 lot、start、end、page。无 Razor 页面，依赖项不含车场工程和诺诺 SDK。

## 运营管理
GET /ops/session 返回身份和已授权的停车场。GET /ops/{module} 读取管理库，按 lot、q、page、日期及对应状态过滤。关键词 q 最长 100 字符，%、_、[ 按字面匹配。配置更新通过 POST 表单提交，需附 X-ParkPay 取值 manage，op 取 create、update，routes 支持 remove。操作权限和写入字段在服务端校验，写入与操作日志使用同一事务。财务流水和日志只读。

运营人员可维护已授权的停车场、域名、渠道、商户、路由、开票企业、广告位、日报及负责人。负责人只读已授权且启用的停车场业务。首个平台运营账号由部署方预置。开户时必须选定一个停车场，编辑不能换场。旧 grants 页面仅读取绑定。

tests/ParkPay.Admin.Api/Operations.ps1 依赖本机 MySQL 并自行建库，已停用，仅供参考。

## 开发
执行 dotnet build ParkPay.Admin.Api.csproj。运营库固定为 SQL Server，调试版只接受 localhost 的 HTTP 请求，发布版要求 HTTPS。在 Site/connectionStrings.config 填好云端连接后，运行解决方案根目录的 ./tests/ParkPay.Admin.Api/Smoke.ps1。联调见同级 ParkPay.Admin.Web 的 README。

## 发布
执行 dotnet build ParkPay.Admin.Api.csproj -c Release。将 Site/Global.asax、Site/Web.config、Site/connectionStrings.config 和 bin/Release 下的程序集分别放入新 IIS 应用根目录及其 bin。仅部署 Release，使用 SQL Server。与车场独立建立应用池。管理前端所在 IIS 站点下将 /api 设置为指向本工程发布目录的独立应用。将 AdminHost 设为管理域名，不含端口。启用 HTTPS，IIS 使用匿名访问让应用处理登录。登录使用 POST /auth/login，退出使用 POST /auth/logout，均需要 X-ParkPay 请求头。会话保留 8 小时，应用池重启需重新登录。

Site/connectionStrings.config 中 PARK_MANAGE_DB 指向 parkmanage；车场未在运营端录入加密连接时读取 PARK_DB_ 加车场编码的条目，配置中没有再读同名环境变量。新建运营库使用 Database/SqlServer/001-schema.sql，迁移步骤见 Database/SqlServer/README.md。operator 用 PP_LotGrant 授权，manager 只看 PP_Account.LotCode 对应的启用车场。连接使用 Windows DPAPI CurrentUser 加密，启用 IIS 应用池加载用户配置文件，切换服务身份或服务器需重新录入。未录入的老场继续读取 PARK_DB_ 加编码。连接信息仅由 API 应用池读取，不在前端设置。生产 SQL Server 2008 R2 尚未联调。


