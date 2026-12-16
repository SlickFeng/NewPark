# 数据库脚本

本项目所有数据库脚本统一放在本目录，由用户在云端 SQL Server 2008 R2 上执行。开发过程不直接连接数据库建表、改表或写数据。

| 目录 | 内容 |
| --- | --- |
| [SqlServer/](SqlServer/README.md) | 当前使用的云端脚本（运营库 parkmanage）。按文件名编号顺序执行。 |
| Generated/ | 由脚本生成、含敏感数据的文件（如 parkmanage-002-data.sql）。已被 .gitignore 排除，执行后可删除。 |
| [Legacy-MySql/](Legacy-MySql/README.md) | 原本机 MySQL 的历史脚本，仅供核对，不再执行。 |

## 已执行记录

| 脚本 | 说明 | 状态 |
| --- | --- | --- |
| SqlServer/001-schema.sql | 建 16 张 PP_ 表 | 已执行（2026-12-14） |
| Generated/parkmanage-002-data.sql | 从本机 MySQL 导入数据 | 已执行（2026-12-14） |
| SqlServer/003-winplus20.sql | 登记 winplus20 车场并授权 local-preview | 已执行（云端已有 winplus20 车场） |
| SqlServer/004-disable-winplus.sql | 停用迁移来的本机 MySQL 车场 winplus 及其域名（不删数据） | 已执行（2026-12-15） |
| SqlServer/005-legacy-sync.sql | 新建旧记录同步表 PP_LegacyRecord、PP_LegacySync（只建表，不改已有数据） | 已执行（2026-12-16） |
| SqlServer/006-lot-params.sql | 新建支付商户与开票参数表 PP_LotParam；商户、开票企业的“凭据变量名”改为选填（不改已有数据） | 已执行（2026-12-16） |
| SqlServer/007-fuiou-channel.sql | 支付渠道“直付”（zhifu）显示名改为“上海富友”，编码不变 | 已执行（2026-12-16） |
| SqlServer/008-legacy-orders.sql | 新建旧系统支付订单同步表 PP_LegacyOrder；PP_LegacyRecord 增加订单号列；同步类型增加 order（不改已有数据） | 已执行（2026-12-16） |
| SqlServer/009-legacy-sync-log.sql | 新建旧记录同步日志表 PP_LegacySyncLog（只记同步时间、条数和错误，不含内容） | 已执行（2026-12-16） |

## 新增脚本约定

- 放在 `SqlServer/`，编号接续现有最大编号，例如 `005-xxx.sql`，文件名写明用途。
- 兼容 SQL Server 2008 R2；开头检查当前库为 parkmanage（或目标车场库）；可重复执行或在已执行时安全中止；多步写入使用事务；不删表、不清数据，除非用户明确要求。
- 文件保存为 UTF-8 无 BOM、CRLF 换行（ODBC 客户端会把开头的 BOM 当成 SQL 文本，报“'﻿' 附近有语法错误”）。
- 不写入服务器地址、账号或密码。
- 新脚本同步加入 `ParkPay.sln` 的 Database 解决方案文件夹，并在上表登记，执行状态由用户确认后更新。
