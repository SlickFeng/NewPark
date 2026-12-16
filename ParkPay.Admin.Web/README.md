# ParkPay 管理前端

独立 React + Arco Design + Vite 工程。npm ci 后运行 npm run build，单独部署 dist 到管理域名根目录。前端通过同源 /api/ops/ 请求管理 API，IIS 的 /api 子应用指向独立后端目录。无需将任何管理文件复制到车场项目。页面地址为路径形式（如 /lots、/orders、/payments；旧地址 /history/pay 等自动指向合并后的页面），dist 中的 web.config 把这些地址改写到 index.html，服务器须安装 IIS URL Rewrite 模块；旧的 ?key= 链接会自动转换。菜单按服务端返回的角色页面清单显示：平台运营看全部菜单，停车场负责人只看本场订单、支付流水、长期卡收费、发票流水、同步记录和修改密码，接口按同一规则校验。

## 本机调试
先按 ParkPay.Admin.Api/README.md 构建调试版。在 ParkPay.Admin.Api/connectionStrings.config 中填写 PARK_MANAGE_DB（云端 parkmanage），车场未录入加密连接时再填写 PARK_DB_ 加车场编码，例如 PARK_DB_winplus20。登录使用 parkmanage 中的 local-preview，本机凭据保存在当前用户的 %LOCALAPPDATA%/ParkPay/preview-login.txt，切勿部署该文件。平台在停车场管理中点击开户即可绑定单场账号，负责人登录后仅展示本场数据。在 VS2017 中按 F5 启动管理 API（IIS Express 49837）。另一个终端在本目录执行 npm run dev，浏览 http://localhost:5176/。前端不需要数据库凭据。开发阶段可把 .env.development.example 复制为 .env.development.local 并填写账号密码，npm run dev 时登录页自动预填；该文件已被 git 排除，生产构建（npm run build）不包含这些值。

## 隔离验证
先构建车场端和管理 API 的 Debug 并安装本工程依赖。填好两个站点的 connectionStrings.config 后，在 PowerShell 执行 ./Verify.ps1。临时启动三个进程，确认车场 49838 不暴露管理路由，前端 5176 能通过开发代理访问管理 API 49837 的三类报表。测试后自动停止。



