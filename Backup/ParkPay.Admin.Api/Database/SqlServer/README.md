# parkmanage 迁移到云端 SQL Server 2008 R2

本机 MySQL 不再使用。运营库 parkmanage 和车场测试库 winplus20 均在云端 SQL Server 2008 R2。所有建表、改表和数据脚本由用户执行，开发过程不直接连接数据库建表。

| 顺序 | 文件 | 说明 |
| --- | --- | --- |
| 1 | 001-schema.sql | 在空的 parkmanage 中建 16 张 PP_ 表，结构等同上级目录 001 至 003 合并后的结果。库中已有 PP_ 表时中止。 |
| 2 | Export-MySqlData.ps1 | 在本机运行，只读本机 MySQL parkmanage，生成 002 数据脚本。不连接云端。 |
| 3 | 002-data.sql（生成） | 按外键顺序导入全部数据，单个事务，末尾核对行数。云端已有数据时中止。 |
| 4 | 003-winplus20.sql | 可选。登记车场 winplus20（sqlserver），授权给 local-preview。可重复执行。 |

## 步骤

1. 在云端确认 parkmanage 库已存在（排序规则建议 Chinese_PRC_CI_AS）。若不存在，先由 DBA 创建。
2. 在 SSMS 中连接云端，选中 parkmanage，打开并执行 `001-schema.sql`。也可用：

   ```powershell
   sqlcmd -S <服务器> -U <账号> -d parkmanage -b -i ParkPay.Admin.Api\Database\SqlServer\001-schema.sql
   ```

   sqlcmd 不带 `-P` 时会提示输入密码，不要把密码写进命令或脚本。
3. 在解决方案根目录构建一次管理 API，然后运行导出脚本，按提示输入本机 MySQL parkmanage 连接串：

   ```powershell
   dotnet build ParkPay.Admin.Api/ParkPay.Admin.Api.csproj
   ```

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File ParkPay.Admin.Api\Database\SqlServer\Export-MySqlData.ps1
   ```

   默认输出 `%LOCALAPPDATA%\ParkPay\parkmanage-002-data.sql`，可用 `-OutFile` 指定。该文件含密码哈希和加密连接串，不要放进仓库或外发，导入后删除。
4. 在 parkmanage 执行生成的数据脚本，核对末尾结果中每张表 ActualRows 与 ExpectedRows 一致。
5. 按需执行 `003-winplus20.sql`。

## 迁移后注意

- 账号、密码哈希、授权、域名、审计等原样迁移，local-preview 的密码不变。
- 停车场的 ConnectionCipher 使用本机当前 Windows 用户的 DPAPI 加密，只能在同一台机器、同一用户下解密。本机原 winplus 车场指向本机 MySQL，迁移后已无用，可在运营端停用或改为 SQL Server 后重新录入连接。
- 管理 API 和缴费端的运营库已固定为 SQL Server，连接串写在两个站点的 Site/connectionStrings.config。填好后运行 Start-Preview.ps1 即可连接云端预览。
- 不要用 sa 作为应用连接账号。建议为 parkmanage 和各车场库分别建立最小权限的登录。
