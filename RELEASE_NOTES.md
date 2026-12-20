# WARNO Lite Modding Tool 发布说明

[中文](#chinese) | [English](#english)

<a id="chinese"></a>

仅列出功能更新和影响使用的问题修复。

## 2.13.0 — 2026-12-20（Windows x64 便携版）

- 在“单位 → 特性与实际能力”中分别核对显示图标、标签和实际配置。按所选 Mod 的结构编辑反应装甲、地形速度表、两栖、前置部署和经验类型。创建向导会带入尚未保存的角色与生产栏位。
- 增加运输与乘员、指挥、投弹策略和烟幕配置检查。侦察页可对照同平台单位、查看项目评级阈值，调整观察强度、反雷达和识别参数。假旗威胁值仅作诊断。游戏内选靶和识别效果尚未实测。
- 合并同文件中互不依赖的能力修改，减少重复解析。短时间内重开能力窗口会先核对文件与底包，再复用索引。嵌套或多义模块会阻止不安全的写入。
- 修复独立规则项目及继承词典识别、部分只读提示和预览说明。新备份在恢复前核对摘要，源码编辑器排除内部备份目录，修正首次覆盖继承文件时的还原与失败回滚。
- **升级前请保留完整项目副本，包括 `.warno-editor`。** 保存新增能力可能将草稿升级至版本 12–16。新业务及源码备份使用清单版本 2，带底包的修改记录还原使用回执版本 5。请用 2.13.0 或兼容版本继续处理。旧备份缺少摘要时会提示。
- **许可变更** 自本版起，项目原创代码与文档使用 [MIT + NO CLAUDE（MITNC-1.0）](LICENSE)。v2.12.0 及此前按 MIT 发布的副本仍适用原许可。游戏资料和第三方组件的权利归属不变。

## 2.12.0 — 2026-12-18（Windows x64 便携版）

- 支持 217301 按文件继承的工程、TacticalUnits、拆分的规则常量和新版武器挂载显示字段。
- 导弹运动按实际结构读取，实体独有参数直接修改实体。首次应用继承 NDF 时在作者目录建立完整覆盖，保留基础包。
- 新增 schema 11 草稿保护和新版官方脚本环境检查。保留旧草稿和备份。旧 Mod 自动迁移暂缓。未进行官方生成或游戏内验证。

## 2.11.10 — 2026-10-21

2.11.10公开版汇总2.11.5–2.11.10，包含AP配套、导弹联动与副本修复、性能优化及创建修复。下列中间版本“本地交付”保留其首次交付状态。新AP/导弹运动/修复草稿使用schema8/9/10，2.11.4不支持；请保留旧草稿和备份。

- 修复新增单位原样继承母版的未解析模块引用时，被误当成新增问题拦截的情况；默认名、自定义名和旧创建草稿均使用经过校验的明确母版来源。
- 保留未验证提示；新增/改变/额外重复的引用、同批声明变化、部署条件变化及已知非法组合继续拦截。纯模块问题明确指出引用或结构无法确认，预览消息接入现有翻译。
- 复用现有前后图与检查结果，不增加全量构图或解析；约3,000单位对照计数一致，50个创建候选的验证分配量下降约19MiB。单单位耗时测量有波动，拟定5%时间门槛未全部通过，不宣称全面性能达标。
- 相对2.11.9无新增运行依赖或草稿格式变化，保留旧2.11.9。未修改真实Mod、运行官方生成器或游戏。本次公开包含上述六个本地版本的成果。

## 2.11.9 — 2026-10-21（本地便携版）

- 优化单位、武器、弹药、师、将军模式、战略Pack及规则的公共打开、草稿分析、预览与刷新；共享语法和候选数据，隐藏页按需建立，模式切换不再触发全界面语言刷新。
- 修复访问弹药页后旧工作区被表格列宽缓存持有的问题；连续切页、编辑、应用、重开十轮均可释放旧工作区。普通预览增加取消入口，正式应用继续完整校验、备份和失败恢复。
- 武器缓存去重，旧性能缓存自动重建；草稿和备份格式保持。修复行内库存列表追加项的分隔符顺序、英文顶部按钮裁切及部分翻译分隔符。
- 完整回归218/218通过，覆盖实际WPF、3,000/10,000单位合成规模和真实项目隔离副本。相同实际副本冷打开从63.4秒降至27.8秒，热打开从约30秒降至三轮中位6.31秒；不同项目与机器负载会影响时长。
- 已知限制：性能目标未全部通过，首次布局和复杂项目仍有超过250ms的心跳间隔；实际大项目私有内存仍可超过2GiB。源码50MB测试为多行注释样本，不代表任意密集50MB文件。未运行官方生成器或游戏，未上传公开发布。

## 2.11.8 — 2026-10-19（本地便携版）

- 导弹副本修复改为单轮身份/引用分析与批量校验复用，纯debug修复不再加载无关单位/武器数据；最终检查只解析变更文件，保留完整提交依赖核对。
- 扫描和预览增加阶段进度、取消与安全关闭，加入草稿复核已有预览；显示必要关联运动草稿、前后值及影响文件，保留无关草稿。
- 共享导弹弹速/加速度规划按实际依赖加载数据，复用既有运动、数值及最终引用检查；已唯一新副本保持，未引用旧重名副本仍可修复。
- 使用真实规模临时副本验证13项纯修复、15项必要组合和显式17项组合的应用/恢复；沿用schema9/10，无新增运行依赖。原包未改，未运行官方生成器/游戏或上传GitHub。

## 2.11.7 — 2026-10-18（本地便携版）

- 修复导弹隔离副本沿用原ClassNameForDebug导致的“Duplicate weapon debug name”错误；新副本独立分配对象名、GUID及debug名，并校验最终候选。
- Mod工具新增“修复导弹副本”：扫描、勾选、预览并保存为草稿，经统一备份流程应用；仅修正可确认的重名工具副本debug身份，原实体、引用与运动数值保留，重复扫描幂等。
- 两模式及中英文支持；修复草稿schema10保留升级前副本，旧版拒读。无新增运行依赖，未运行官方生成器或游戏，未上传GitHub。

## 2.11.6 — 2026-10-17（本地便携版）

- 导弹弹速、最大加速度联动Ammo与实体的默认/失控配置，支持两模式及单项、批量编辑。固定值同步，比例和运算分别使用独立原值，打开不扫改，撤销保留原差异。
- 补齐导弹实体隔离，沿武器单位范围或弹药共享范围处理，其他Ammo保持；预览列出实体和配置前后值，专业源码入口可定位实体。
- 联动纳入完整依赖、备份/失败恢复及修改记录；两组同名速度字段按完整路径还原。新草稿schema9保留升级前副本，旧版拒读；无法解析结构不退回半套修改。
- 无新增运行依赖。本地交付，未上传GitHub、运行官方生成器或游戏。

## 2.11.5 — 2026-10-16（本地便携版）

- 将伤害族设为AP时自动配套穿甲标记与距离规则；单项、批量、基础/专业模式共用。有效既有阶梯保留，nil或缺失字段补齐默认175 GRU/1 AP，必要时在当前Mod内创建专用规则。
- 家族与自动配套一起保存、应用及撤销，沿武器单位范围隔离或弹药全部引用范围处理；原始Index保持不变，不自动补偿远距穿深。已有AP可在距离窗口补齐配置，打开项目不扫改历史数据。
- 距离窗口支持继续调整未应用的联动草稿，区分未启用/缺失/无法解析，长状态换行显示。新草稿schema8保留升级前副本，旧版明确拒读；无新增运行依赖。
- 本地交付，未上传GitHub、运行官方生成器或游戏。

## 2.11.4 — 2026-10-09

- 弹药与武器新增两层预拦截：非法单值不覆盖有效草稿；需要配套的组合可暂存，最终非法则禁止应用，保留草稿和正式文件。
- 应用前统一检查同时射弹/齐射数、点地次数与关闭开关的冲突、共用弹药箱、飞机库存数组及部署模块依赖；覆盖局部隔离、共享修改、批量、武器结构与可识别源码候选。
- 表单就地显示关联问题与每发补给。短装填0.1秒、补给0.001及点地缺省次数仍为待核实参考，仅提示，不静默修复。
- 无新增用户运行依赖或草稿格式变化。未运行官方生成器或游戏；编译环境与结果判定不在本次范围。

## 2.11.3 — 2026-10-08（本地便携版）

- 专业模式新增“在工作台中查看”：从单位、武器、槽位、弹药、师、战略编制及规则进入对应源码；参数行提供紧凑定位按钮，表格行支持右键入口。
- 复用工作台窗口和标签，在当前缓冲重新定位并选中代码；同名或多处来源列出候选，缺失目标说明原因。新增“返回来源页面”。
- 保留未保存源码和业务页状态，区分表单草稿与共享源码，不自动应用或生成。无新增运行依赖或草稿格式变化。

## 2.11.2 — 2026-10-07

- 专业模式新增“游戏规则 → 距离与比例尺”，编辑所选 Mod 的 LBU→GRU 全局换算系数；只接受正数，缺失或不明确结构不补建。沿用草稿、预览、备份及失败恢复；不自动批改速度、射程或模型。
- 无新增运行依赖或数据格式，保留旧草稿和备份。比例尺游戏内效果尚未实测。
- 新增公路速度倍率单项和批量编辑，基础／专业模式均可用；原“最大公路速度”更名“公路显示速度”，两项独立修改。

## 2.11.1 — 2026-10-05（本地便携版）

- 单位检查器可删除任意来源的正式单位，不再要求本工具创建备份；保留取消创建和撤销删除。
- 专业模式增加强行删除，允许保留未解决引用及接受未验证范围；预览、应用结果和正式记录列明残留，提供工作台定位。
- 引用扫描覆盖自建目录NDF，支持精确清理/替代及备份恢复；共享资源保留。强行模式仍校验目标、写入基线和替代目标，并与源码草稿协调。
- 新删除草稿schema7、删除载荷v2、单位历史v2；旧版明确拒读，原有v1删除草稿继续严格核对来源。删除编号保留，防止自动复用。
- 使用合成项目验证，未运行官方生成器或游戏；残留引用可能导致生成或加载失败。工作台仍保留既有预览功能与验证限制。

## 2.11-preview.2 — 2026-10-04（本地优化预览）

- 修正应用后无关标签的基线、只浏览文件的转码范围，以及保存期间继续输入的状态；仍可编辑所选 Mod 任意目录内的全部 NDF。
- 合批与流式保存草稿，后台分析、内容校验索引缓存、增量文件树；搜索分批返回并分页，显示全部命中数量，Ctrl+A 仅选择当前页。
- 新增按行对齐的差异块与跳转、窄窗单栏比较、替换预览和整批撤销、独立定义候选、按需恢复标签、三方差异导航与备份总览。
- 无关联业务草稿可单独应用；检查与应用共用源码组合候选，增加可识别航空组合和新旧规则错误区分。未识别语义仍明确列出，完整编译/引用分析未提供。
- 构建、源码专项、窗口回归及性能对照使用合成项目。schema6 与旧版拒读保护不变；大文件仍可能占用较多内存。干净 Windows、真实跨屏 DPI/IME、低权限与磁盘不足实机、游戏效果仍待验证。

## 2.11-preview.1 — 2026-10-04（本地预览）

- 新增内置开发者工作台，可编辑所选 Mod 根目录及任意子目录的全部 NDF 和配套 CSV，业务模块缺失也可使用；支持多标签、新建 NDF、搜索与选中替换、大纲、有限补全和定义/文本引用导航。
- 源码自动草稿使用 schema6，支持关闭重开、三方核对、整组差异与应用、独立源码备份和中断恢复；协调表单依赖和项目写入，保留原引用/字段工具。
- 中英文、七主题、自适应布局；内置 AvalonEdit（MIT），随便携包分发。未知语义须在应用前核对；大文件简化分析并有较高内存占用。完整跨文件业务校验、干净 Windows、真实 DPI/输入法及游戏效果仍未验证。本地交付，未上传 GitHub。

## 2.10.1 — 2026-10-03

- 单位“机动与续航”新增固定翼高度、最低高度、转弯半径、俯仰、滚转、滚转速度、撤离角度，以及直升机飞行／近地高度和上升速度；复杂姿态参数置于专业模式。
- 航空最大速度沿用原入口，同步通用与航空运动模块，支持单项、批量、组合草稿和恢复原有差异；未应用草稿不修改正式Mod。
- 应用前核对高度组合、当前Mod上限、字段基线和关联草稿。含航空编辑的草稿升级为schema5，旧草稿仍可读取；旧版拒读新格式。新字段支持2.10修改记录的统一数值还原，并验证航空组合。
- 沿用2.10-preview.6修改记录与还原能力。独立入场高度、攻击策略和全局高度编辑不在本次范围；未验证游戏内效果。

## 2.10-preview.6 — 2026-10-03

- 支持已有具名对象内已知标量字段的独立行新增/删除：新增按记录原值，删除核对新版行，已满足不重复插入；已有数值仍使用统一方式。
- 可与既有数值、MAP及词典还原组合，保留新版无关字段、换行、缩进和注释；明细列出增删原值、结果和完整字段路径，继续支持独立打开记录、应用、重开识别和恢复。
- 修改包、回执及核对进度格式不变。按本轮要求优先常见修改，复杂模块/引用/身份适配和少见冲突继续暂缓；已有写入与备份保护保持。

## 2.10-preview.5 — 2026-10-01

- 已知 NDF 字符串／枚举冲突接入逐项“保留新版内容／使用记录内容”，覆盖已有具名对象的国家、角色、阵营和生产栏位；多个冲突分别处理，原有统一数值方式保持。
- 选择绑定字段和完整三方原文，目标变化后旧选择失效；引用、注册身份、未知字段及结构变化不能强行套用。保留新版继续明确显示为原修改未还原，支持保存进度、关闭重开和备份恢复。
- 含 NDF 选择时使用第4版回执、第2版核对进度，旧格式继续读取，便携修改文件格式不变。请用本版或之后兼容版本管理新回执／进度；其余操作继续沿用原版本。
- 界面统一为内容/冲突术语，显示所选字段全路径，窗口缩小时保持所选明细可见。复杂身份适配与自动重编号仍未实现，官方生成和游戏效果未验证。

## 2.10-preview.4 — 2026-10-01

- 新增已知数量 MAP 的按键还原：混合数值修改、新增和删除；已有值使用全局方式，新增键保持原值，删除前核对新版，保留其他新版键与原文。
- 支持独立行条目的增删、末项逗号、目标换行/缩进及已满足识别；未知键、复杂结构、占用或新版改过的删除项继续阻止整组写入。
- 明细显示 MAP 增删、完整字段路径和冲突原值；对象对应失败时保留已获得的数值明细。UnitIds/DivisionIds 明确作为注册身份，不参与数量计算，注册编号及已知 MAP 重复检查补齐。
- 包、核对进度和回执格式沿用上一版。MAP结构变化仍整体处理，不开放自动重编号、复杂列表/模块适配；未运行官方生成、游戏或上传发布。

## 2.10-preview.3 — 2026-10-01

- TOKEN 词典按文本列合并，保留新版其他语言、行顺序、换行及编码；同一格双方均改时可明确选择保留新版或使用记录文本。
- 保留新版的文本单独显示为原修改未还原，处置写入第3版回执，支持重开核对与备份恢复；不增加逐字段数值模式。
- 新增“核对与进度”：主动保存/读取尚未应用的对应、暂缓和文本选择。每次保存保留旧快照，目标或回执改变时拒绝沿用过期选择。
- 保持单文件修改格式及旧回执读取；本版处理的目标需本版或之后兼容版本管理。改善窄窗口与缩放下的冲突明细。复杂机制适配和自动重编号未实现，官方生成及游戏效果未验证。

## 2.10-preview.2 — 2026-10-01

- 新增“选择对应对象”：已有对象改名或移动后，对完全可解释的已知数值修改，从目标Mod选择同类型候选并重新预览；新版身份、引用和无关内容保持。
- 新增按依赖组暂缓、纳入和部分还原后继续。仅已知数值变化可拆组，结构、资源和未知关系保持整体；已应用组不重算，剩余工作和已应用对应写入第2版回执。
- 继续读取preview.1修改文件与旧回执；备份按从新到旧恢复，外部变化或另一包/数值方式阻止沿用旧基础继续。后续批次失败不会撤掉先前成功批次。
- 补齐数值计算冲突的原值展示，修正外部修改后误报完整应用。未自动重编号，未运行官方生成、游戏或上传发布。

## 2.10-preview.1 — 2026-10-01

- 新增“修改记录与还原”：读取已有Mod与指定基础／官方base.zip，对全部纳入文件提取净差异，导出独立`.wlmtchanges`文件并重新读取，包含原文、资源及新增／删除。
- 全包统一选择比例或增减；可对新版基础预览已支持数值、对象和TOKEN词典的还原，保留新版无关内容。未知结构或基线不足明确显示，不静默遗漏。
- 接入整包事务、备份恢复、外部修改检查和重复应用保护。中英文、双主题及窄窗口实际操作已检查。
- 当前为本地预览，复杂对象映射、编号重分配和依赖组部分应用未开放；未执行官方生成或游戏验收，不调用UpdateMod。

## 1.9.21 — 2026-09-29

- 新增武器/弹药“距离规则与伤害查询”：普通模式改已识别动能 AP 弹的距离间隔，专业模式可改每阶 AP 或选择已有阶梯。175→500 等修改按所选范围隔离必要引用。
- 专业游戏规则新增伤害/抗性矩阵与共享距离阶梯：支持物理及压制族、单格/档位范围、固定值/乘加/上下限、保零、变动预览及完整引用链。
- 目标单位四面抗性可查询静态系数；明确区别正式文件、未应用草稿与最终实战伤害。改变间隔不自动补偿最大射程穿深。
- 新操作接入草稿格式 4、组合校验、备份与失败恢复；修复独立弹药项目的默认入口及应用后伤害数据刷新。基础/专业和中英文界面已验证。
- 不扩展家族/档位结构或编辑压制映射、全局穿甲算法。未运行官方生成器或游戏验收。

## 1.9.20 — 2026-09-28

- 单位页新增“机动与续航 → 补给 → 补给总量”，基础/专业模式和中英文均可用，支持固定值、百分比及专业公式批量修改。
- 接入现有草稿、预览、备份与失败恢复；只修改选定单位的既有直接数值，缺失、多义或表达式字段不猜测写入。不改变补给速度或弹药消耗。
- 本版未运行官方生成器或游戏验收。

## 1.9.19 — 2026-09-28

- 专业模式补齐弹药盘点的 35 项：5 项既有字段支持受控补建，新增 30 项布尔、数值及引用入口；原生未声明和显式 False 分开显示。
- 支持缺失射后不理、同节点多个字段及命中规则子字段新增，接入单条、共享批量、武器局部副本和新槽弹药草稿。缺失数值不能按 0 做公式。
- 增加当前 Mod 图片/命中表现/类别/导弹/说明候选、标签核对和字段搜索；中英文控件统一，技术详情按需展开。
- 专业草稿版本 3 防止旧版本误写；正式应用复核结构和资源依赖，保留备份及失败恢复。保留既有武器槽预览边界；未运行官方生成器或游戏验收。

## 1.9.18 — 2026-09-26

- 修复自定义师徽只写图片与纹理声明、漏写纹理库登记的问题。新师徽的 PNG、声明、Normal 状态登记与师引用进入同一可恢复事务。
- 支持修复旧版已应用的自定义师徽：在“名称与徽章”保持当前师徽，加入草稿并应用即可补登记；保留原 PNG、标识与名称，重复操作不重复登记。之后须重新完整生成 Mod。
- 师徽提交前复核纹理库与现有 PNG；缺失图片、重复键、错误引用和歧义纹理库阻止写入。
- 武器槽功能继续保留 1.9.17-preview.1 的适配边界与预览状态。本版未运行官方生成器或游戏验证。

## 1.9.17-preview.1 — 2026-09-26

- 增加武器槽编辑器：真实新增、复制、删除与撤销；独立或共用弹药箱，默认当前单位隔离，专业共享作用域，新槽参数可继续编辑。
- 受控跨单位挂载移植、同类型炮塔参数复制、无武器初始化与解除武装；适配直接挂点瞬发/连续开火表现，未知、导弹下标及步兵手持关系明确阻止。
- 新建单位和待创建草稿接入同一编辑器；批量按单位显式选定目标，再一次保存。草稿外层版本2保护旧程序，版本1原文备份保留。
- 合成事务测试覆盖组合、来源冲突、共享隔离与失败恢复。新增窗口实际视觉验收被桌面自动审批阻止；未运行官方生成器和游戏验证，交付为本地预览版。

## 1.9.16 — 2026-09-25

- 大型 Mod 打开时复用 ZIP 缓存目录，经验校验基线按相关草稿/操作准备，减少首屏重复刷新；规则页和地形编辑器按显示/展开构建，加载提示跟随实际阶段。
- 新经验草稿使用带版本的紧凑校验摘要，保留完整路线、效果与共享引用证据；旧草稿继续读取并按原格式编辑，新经验草稿须由 1.9.16 或后续兼容版本处理。经验自动保存移出界面线程，离开前等待最新输入保存。
- 本修订升级后 Mod 缓存仍需重建一次；首次重建与之后的缓存打开耗时不同。
- 修复 GSHG、M134 等弹药原有固定翼射程 35/0 导致压制伤害等无关批改无法加入草稿或应用的问题，保留原始射程。
- 单条、批量及局部修改共用射程校验规则：最大射程为 0 时兼容原有正最小值；实际修改正最大射程的范围时仍拒绝上下限倒置。无变化批次不再因未改射程报错。

## 1.9.15 — 2026-09-24

- 加快缓存打开：按源文件复用索引与解析数据，共享读取和单位候选；缓存保存移至后台。
- 应用完成后只回读本次变更和检测到外部变化的文件，重建相关数据，保留页面、对象、搜索、筛选、排序、勾选、折叠与滚动。
- 单位字段、名称、共享弹药、局部武器、师正文、规则、结构操作和单位图片沿用同一刷新入口；未选草稿按新数据重新解析。
- 正式预览和提交继续使用新鲜读取、字节校验及备份；已写入但刷新失败时明确提示重新打开，避免重复应用。
- 本版升级后旧缓存会自动重建一次；未修改真实Mod，未运行生成器或游戏验证。

## 1.9.14 — 2026-09-24

- 修正地形规则标题比其他规则分类更小、更细的问题；规则、经验与地形共用标题层级及主题样式。
- 统一地形分层缩进与间距，长标签/参数换行后数值框和布尔选择框保持对齐，窄空间下自动换行。
- 师简介统一分段标题样式；保留原有数据、草稿与应用操作。
- 新增同屏格式对照与控件位置验证，相关WPF回归通过；检查中英文、基础/专业、明暗主题和模拟布局缩放。未做真实跨屏DPI、生成器或游戏验证。

## 1.9.13 — 2026-09-24

- 战术师新增“师简介”：直接从本机游戏包提取游戏玩法与历史正文，支持中英文原文参考、缓存、刷新、取消及多段落编辑，无需另装解包工具。
- 正文加入草稿后，通过独立token联合写入师字段与UNITS.csv；保留其他使用者原文，支持同批名称修改、预览及备份恢复。切换参考语言不覆盖输入；自定义文本为所有语言的默认正文，不自动翻译。
- 游戏规则新增地形规则。基础模式只保留已识别的既有步兵减伤组合；专业模式编辑既有承伤倍率、隐蔽、视线、通行、航空和可燃性字段，高度只读。
- 按当前Mod扫描地形，支持仅地形规则项目；不为缺少组合补零，不启用注释，不开放组合或地形定义增删。重复键、异常结构和过期提交阻止写入。
- 修复首次打开规则页时对象页面可能残留的问题。完整120/120回归通过，并完成本机原版正文只读提取核对。
- 未修改真实Mod，未运行官方生成器或游戏验证。

## 1.9.12 — 2026-09-22

- 弹药列表新增独立勾选、全选当前筛选、清空选择及隐藏已选数量；多选后原右栏切换批量检查器，交互沿用单位页。
- 共有字段分组统一设值，混合值留空；固定值/百分比与专业公式、上下限及显式取整，按每条弹药的有效草稿值计算。
- 完整逐行预览及可搜索使用者列表。弹药页始终修改共享本体并显示全部影响，支持未使用弹药和仅有弹药文件的项目。
- 复用弹药草稿、关联应用与备份恢复；阻止局部同字段覆盖、历史批次冲突、过期文件/引用/草稿提交，保留源文件未改内容与换行。
- 撤下旧“批量修改武器”窗口入口，保留历史草稿应用/移除与备份恢复。修正窗口版本显示，保留单位图片等现有功能。
- 未修改真实Mod，未运行官方生成器或游戏验证。

## 1.9.11 — 2026-09-20

- 武器页新增独立批量窗口，跨单位/Weapon勾选真实挂载，支持完整筛选结果、搜索、当前Mod条件筛选与隐藏已选数量。
- 覆盖现有可解析库存、数量、显示、Ammo替换、炮塔角度、弹药性能和行为字段；固定值/百分比及专业公式，明确取整、完整逐行预览和共享影响。
- 同箱/同炮塔去重；所选Ammo挂载精确隔离。按单位最终组合生成副本，相同结果复用，不同单位的不同值不会相互覆盖；局部副本继承共享的其他字段修改。
- 独立批次草稿、明确替换重叠范围、关联依赖应用、引用/基线复查与多文件备份恢复。替换Ammo后新增参数以最终Ammo为准；旧Ammo参数与后续替换冲突需移除旧批次重新预览。
- 待创建单位先应用创建；待删除单位禁止批改。保留1.9.10图片功能。未修改真实Mod，未运行生成器或游戏。

## 1.9.10 — 2026-09-19

- 单位检查器新增“修改单位图片”：选择当前Mod已有图片，或导入PNG/JPEG并在独立窗口裁剪、缩放查看及处理圆形透明区域；保留原比例和透明度，不套用师徽模板。
- 已有单位和待创建单位均支持图片草稿及重开预览。自定义图片使用独立PNG和按钮纹理键，只重定向所选单位；原图与共享者保留。
- 图片、纹理声明和单位引用纳入同一可恢复应用流程；支持与新建/改名同批提交，检查资源冲突、外部变更与失败恢复。
- 不改变单位3D模型或涂装。应用后仍需生成Mod；本版尚未运行生成器或验证游戏内显示。

## 1.9.9 — 2026-09-18

- 新建单位注册继承当前Mod可确认的母版路径，默认变量名使用母版名加递增序号；专业模式支持待创建及正式单位改名，联动引用，保持GUID、名称token和注册编号。已有错误注册可单独修复。
- 新增“特性与实际能力”：15类特性配套，区分教官、IFV角色及SIGINT合法变体；专业模式可自由增删、替换和清空当前Mod可解析的已有能力，显示标签独立编辑。
- 支持取消未应用创建及删除本工具已创建单位；核对来源，预览引用清理或替代，保留共享资源，删除编号不自动复用。待删除状态可撤销，正式删除支持文件级备份恢复。
- 三项接入既有草稿与事务，组合普通字段、经验路线和其他编辑；提交前重新检查输入、依赖和草稿变化。未知或多义结构说明原因并阻止相关写入。
- 本版验证为合成事务、失败恢复及WPF界面检查；未运行官方生成器或游戏，未修改用户真实Mod。

## 1.9.8 — 2026-09-17

- 游戏规则新增“经验与老练度”，按大类→路线→等级组织，基础/专业模式均可用，支持搜索及中英文。
- 编辑当前Mod已有路线的各级门槛及已识别效果数值，保留原修饰类型、未知效果、等级标签和未改文本；显示共享使用者及来源。
- 等级改动进入草稿，门槛/效果跨文件联合预览、备份与失败恢复；应用前重新检查共享影响，支持与单位路线切换同批提交。
- SF缺省0级、固定翼空效果包及自定义实际等级结构如实显示；多处共享或语义未支持的效果只读，不自动补建。
- 本版不创建单位独立路线、不扩展游戏等级上限、不自动改游戏提示文本；未运行游戏验证经验计算公式。

## 1.9.7 patch1 — 2026-09-17

- 修复已有师徽从后台加载后，打开图片编辑或固定模板时出现“调用线程无法访问此对象”的错误。导出PNG不再读取后台解码器元数据，像素和透明度保持。

## 1.9.7 — 2026-09-16

- 基础信息增加经验类型选择，候选来自当前Mod有效四档配置；展开显示实际等级效果，切换走草稿、预览和备份流程。
- “名称与徽章”保留选择已有师徽，新增可搜索的缩略图库、PNG/JPEG导入及独立图片编辑窗。支持缩放、矩形裁剪、圆形内/外透明、撤销与重置。
- 十种固定师徽模板支持0–3位番号：近卫、东德、空降、黑盾、波兰四种几何、捷克两种中央符号；捷克可选四种既定配色（深蓝/红/金黄/橄榄灰）。波兰伞锚不在模板内。
- 自定义PNG、纹理声明、目标师引用联合预览、应用和备份恢复；草稿保存图片及编辑参数，原图保持。
- 设置新增面板独立弹出开关，默认大面板，可选折叠分组；双击标题打开，关闭归位。师徽编辑器始终独立弹出。
- 模板包含重构底图，非原版像素还原。自定义师徽尚未运行AssetCooker或游戏内验收。

## 1.9.6 — 2026-09-16

- 同版本界面修补：游戏规则按大类/小类两层折叠，保留展开状态与搜索；SP改为左右浏览编辑布局，支持窄窗口切换、明确引用跳转和未保存编辑保护。

- 对齐创建 Mod 与开发模式按钮；欢迎页增加创建新 Mod 入口。
- 战术师列表显示师徽，支持国家、阵营、师类型、草稿状态筛选；单位池数量单元格编辑时水平、垂直居中。
- 单位主页面以外的筛选统一通过居中窗口打开，保留选择并支持清空。
- 武器页“挂载”增加已有 NbWeapons 字段，沿用当前/所选单位与全部引用作用域及必要共享隔离。
- 独立战略 Pack（SP）模块可编辑现有 Pack 的单位、运输、老练度与名称，显示编制引用并可双击跳转。共享本体修改影响所有引用者；重命名同步引用并检查名称冲突。编制的数量与索引继续在将军模式编辑。
- 自动产生的 Pack 使用带 `_mod_` 标记的单位、运输和老练度名称，重名自动追加短序号；可手动生成可读名称。
- 游戏规则按对局、经济、AI、战斗行为、后勤、将军模式、空军七类组织，搜索可跨分类。
- 空军布局提供网格方案与卡片倍率，数量由行列相乘确定，联动三个界面文件。倍率相对当前正式文件中的卡片尺寸，重复预览不累乘；应用后重载以新尺寸为1×。连续起飞间隔、撤离开火及撤离高度仅在专业模式显示。
- 本轮通过合成数据事务/恢复与WPF界面检查；空军布局和NbWeapons的游戏内效果未在本轮实测。

## 1.9.5 — 2026-09-11

- 单位检查器显示肖像：宽栏小图、窄栏查看按钮，点击放大；优先当前 Mod 图片，其余从本机 WARNO 读取并缓存，缺图不影响编辑。
- 新增战术师模板创建及名称/已有师徽修改；新师独立注册规则、费用和默认牌组，名称与资源引用统一进入草稿事务。新师草稿可从创建窗口继续编辑，应用后可调整单位池等参数。
- 新建单位支持固定槽位逐槽选择当前 Mod 已有 Ammo、恢复母版，并显示共享弹药箱及可推导弹量；自动隔离改动的 Weapon，保留模型、动画与挂架。
- 修复新建单位独立 Weapon 与其他武器草稿一起应用时被误报为悬空引用的问题。
## 1.9.4 — 2026-09-10

- 移除武器页“替换为已有 Weapon”选择框与保存按钮；保留当前 Weapon、挂载选择及右侧已有 Ammo 替换字段。

## 1.9.3 — 2026-09-10

- 新增上次成功打开 Mod 的本机解析缓存，加快再次打开；缓存只保留最近一个 Mod，文件变化、程序更新或缓存损坏时自动重新加载。
- 设置→常规增加缓存开关和清除入口，默认开启，下次打开生效。游戏名称缓存独立保留。
- 最新草稿仍从当前 Mod 恢复；正式预览与应用继续重新读取、校验原文件。

## 1.9.2 — 2026-09-10

- 原版名称改为从本机 WARNO 安装提取并缓存，支持 EDat v2/v3；新版不再内嵌游戏名称快照，也不需要外部解包工具。
- 自动查找游戏，设置中可选择游戏目录及刷新名称；原版词典不可用时保留普通参数编辑，名称创建/修改需先加载词典。
- 将军模式列表统一名称样式、留白和对齐，列序为名称、国家、类型；类型来自当前 Mod 的战略地图图标，支持中英文，未知值保留。

## 1.9.1 — 2026-09-09

- 列表增加行高和留白，文字垂直居中，改善单位页拥挤。
- 自动列宽依据当前筛选结果的实际内容分配，空间允许时以至少90%的条目完整显示为目标；窄窗口保留可读列宽与横向滚动。
- 左侧功能模块恢复备注说明，模块项和侧栏适当加大。
- 工作区内容沿面板圆角收边；软件窗口普通状态采用圆角，最大化贴屏，还原后恢复。

## 1.9.0 — 2026-09-09

- 重做正式编辑器主框架：项目顶栏、紧凑导航和全局草稿入口；设置与模式移至左下角。
- 首次启动及无效主题配置默认白蓝，保留七套主题和已有个人设置。
- 单位、武器、弹药使用统一字段行，名称、原参数和输入对齐。
- 单位多选在同一个右侧区域切换为批量编辑；混合值输入留空，避免误写为零。
- 草稿总览集中提供批次、部分应用和事务备份/恢复；单位创建、引用隔离、战术师、将军模式、游戏规则和专业工作台继续可用。

## 1.8.7 — 2026-09-09

- 禁止同时打开多个程序实例；重复启动时提示“已在运行”，确认后退出。

## 1.8.6 — 2026-09-09

- 批量编辑的原参数备注移到输入框右侧，输入控件保持对齐。
- 全界面滚动条滑块加粗，长列表中的滑块也更容易看见和拖动。
- 左侧功能模块列表支持上下滚动，窗口较小时仍可访问底部模块。
- 主窗口标题栏适当增高，改善最大化时的视觉比例。
- 表格列宽随可用空间自动调整，优先显示完整表头；窄区域保留最小可读宽度，必要时可横向滚动。
- 修复修改后立即切换项目或关闭窗口可能丢失最后输入的问题；保存失败时保留当前项目和输入，支持重试。

## 1.8.5 — 2026-09-08

- 修复合法游戏常量被误报为语法错误的问题。
- 各编辑模块的修改项旁显示原始参数名，方便对照。

## 1.8.4 — 2026-09-08

- 新增“游戏规则”编辑，可调整初始资金、参战名额等全局参数。
- 基础模式简化护甲与视野编辑，空中视野参数按原比例联动；侦察门槛支持预设与自定义。
- 单位特性支持搜索、添加和删除标签；专业模式支持自定义标识。
- 专业工作台支持编辑已识别的数值参数。

## 1.8.2 — 2026-09-08

- 弹药支持游戏内名称显示、搜索和改名；弹药页改名影响该弹药的全部使用单位。
- 将军模式增加可搜索的多选筛选和国家列，中文基础模式显示中文国名。
- 将军草稿与应用确认显示具体修改前后值。
- 修复弹药搜索框与筛选重叠、名称列过窄的问题。

## 1.8.1 — 2026-09-08

- 共用名称的单位可独立改名，不影响其他单位。
- 战术师列表按国家排序。
- 切换单位时只展开最后手动展开的分区。

## 1.8.0 — 2026-09-08

- 新增单位创建向导：从现有单位创建变体，可独立武器配置并加入所选师。
- 增加将军、战术师、武器和弹药筛选，以及师内卡片参数编辑。
- 特色单位与标签支持搜索、多选；批量修改可直接加入草稿。
- 问题中心支持批量忽略与恢复问题记录。

## 1.7.1 — 2026-09-08

- 修复自动查找 Mod 时重复列出同一目录的问题。

## 1.7.0 — 2026-09-08

- 普通模式开放已显示字段的编辑，并恢复独立弹药入口。
- 增加主题选择与自定义图片背景。
- 草稿支持多选、部分应用和部分删除；专业批改支持固定数值加减。
- 将军编制显示原版中英文名称，专业模式可查看和编辑编制索引。
- 新增自动查找 Steam 中的 WARNO Mod；单位和运输选择增加筛选、全选与清空。

## 1.6.0 — 2026-09-08

- 新增将军模式：编辑连排编制、单位、数量、老练度和运输，支持连排增删、移动、排序、总部设置及改名。
- 支持编辑战略棋子的行动点、移动、战斗角色、控制区、支援范围等属性。
- 新增语言与默认模式设置，支持简体中文和英文。
- 新增专业引用工作台、字段搜索和修改前后源码对照。

## 1.5.0 — 2026-09-07

- 普通模式支持自定义前置部署数值，并提供当前 Mod 的预设档位。
- 改善应用预览响应，减少等待时的界面卡顿。
- 战术师支持搜索并一次选择多种运输工具。
- 单位与武器列表增加全选当前筛选、清空选择和已选计数。
- 武器挂载弹药支持搜索选择；减少无关描述符造成的问题提示。

## 1.4.0

- 单位筛选支持“全部条件 / 任一条件”；类别、角色和师标签改为选择器。
- 新增多单位批量检查器，可直接修改共有参数。
- 支持为结构兼容的单位补充前置部署设置。
- 新增护甲、伤害类型及溅射参数编辑，ECM 以正百分比显示。
- 扩展武器、单位和运输搜索，改善大型候选列表的响应。
- 战术师费用曲线改为分格输入；移除默认卡组编辑，已有卡组数据保留。
- 弹药页增加使用者查询；修复合法 MAP 数据被误报为语法错误的问题。

## 1.3.0

- 单位、武器和弹药字段按类别分组折叠；单位筛选支持多选标签。
- 新增问题中心，区分 Mod 问题与工具问题，支持复制诊断。
- 接入官方 Mod 创建、生成、开发启动和上传入口。

## 1.2.0

- 新增草稿总览，可查看修改前后值与影响范围。
- 弹药页支持直接编辑共享弹药，并显示关联武器和单位数量。

## 1.1.0

- 新增黑蓝、白蓝主题，支持即时切换和保存。
- 工作区各栏可拖动调整宽度，对象列表支持按文件和行号排序。

## 1.0.1

- 修复打开含单位模块的 Mod 时可能闪退的问题。

## 1.0.0

- 支持打开结构兼容的 WARNO Mod，编辑单位数值与名称、武器和弹药参数、战术师单位池及费用。
- 支持批量赋值、公式调整和影响预览；武器修改可限定到所选单位。
- 编辑自动保存为草稿，正式应用提供校验、备份和恢复。
- 提供 Windows x64 便携版，解压即用。

---

<a id="english"></a>

# WARNO Lite Modding Tool — Release Notes

[中文](#chinese) | [English](#english)

Feature updates and fixes that affect everyday use.

## 2.13.0 — 2026-12-20 (Windows x64 portable release)

- In **Units → Traits and abilities**, review icons, tags and actual settings separately. Edit reactive armor, terrain speed tables, amphibious movement, forward deployment and experience types where supported by the Mod. The creation wizard now passes unsaved role and production choices to this window.
- Check transports, passengers, command, bombing behavior and smoke settings. Compare recon profiles across similar units, inspect project rating thresholds and adjust optics, anti-radar and identification parameters. False-flag threat values are read-only diagnostics. In-game targeting and identification remain unverified.
- Independent ability edits in one file now share a planning pass. Reopening the window can reuse indexes after the files and template have been checked. Ambiguous or nested modules block unsafe edits.
- Fixed detection of rule-only projects and inherited dictionaries, some read-only messages and preview summaries. New backups are checked before restore. The source editor excludes internal backups. Undo and rollback now preserve inheritance on first overrides.
- **Keep a full project copy including `.warno-editor` before upgrading.** Saving new abilities may upgrade drafts to schemas 12–16. New business and source backup manifests use version 2. Change restores with a base archive use version 5 receipts. Continue with 2.13.0 or a compatible version. Older backups without digests show a warning.
- **License change** Starting with this release, original project code and documentation use [MIT + NO CLAUDE (MITNC-1.0)](LICENSE). Copies released under MIT through v2.12.0 retain their original terms. Game content and third-party components remain under their respective terms.

## 2.12.0 — 2026-12-18 (Windows x64 portable release)

- Added 217301 file inheritance, TacticalUnits, split rule constants and weapon mount display fields.
- Missile movement follows the actual declarations, including entity-only motion. Applying an inherited NDF creates a complete local override and preserves the template.
- Added schema 11 draft protection and updated checks for official scripts. Keep existing drafts and backups. Automatic migration is deferred. Official generation and in-game behavior remain untested.

## 2.11.10 — 2026-10-21

The public 2.11.10 release combines 2.11.5–2.11.10: AP integration, missile motion and duplicate-identity repair, performance improvements and unit-creation fixes. Local-delivery labels below retain the intermediate versions' original status. New AP/motion/repair drafts use schema8/9/10, unsupported by 2.11.4; retain existing drafts and backups.

- Fixes unit creation rejecting unchanged, unresolved module references inherited from its template. Default names, custom names and existing creation drafts use explicitly validated template provenance.
- Retains unverified notices. New, changed or extra repeated references, edited declarations, changed deployment requirements and known invalid combinations remain blocked. Module-only failures now identify the relevant problem; preview messages use the existing translation system.
- Reuses the existing graphs and checks without extra full-project parsing. Counts match on the approximately 3,000-unit sample; validation allocations for 50 creation candidates drop by about 19MiB. Single-creation timings vary and the proposed 5% timing gate was not fully met; this is not a claim of comprehensive performance acceptance.
- No new runtime dependency or draft format compared with 2.11.9. Keeps 2.11.9; no real Mod writes, official generation or game testing. This public release includes the six local versions described above.

## 2.11.9 — 2026-10-21 (local portable build)

- Improves shared loading, draft analysis, previews and refresh across units, weapons, ammunition, divisions, Army General, Strategic Packs and rules. Syntax and choices are shared; hidden views initialize on demand; mode changes no longer broadcast a language refresh.
- Releases old workspaces previously retained by ammunition table sizing. Ten rounds of cross-module editing, applying and reopening passed retention checks. Ordinary previews support cancellation; formal application retains complete validation, backup and recovery.
- Deduplicates weapon caches and rebuilds older performance caches without changing draft or backup formats. Fixes inline inventory-list append separators, clipped English header buttons and translation separators.
- Full regression: 218/218, plus actual WPF and 3,000/10,000-unit synthetic scale checks. On the same isolated real-project copy, cold opening improved from 63.4s to 27.8s; warm opening improved from about 30s to a three-run median of 6.31s. Results vary by project and machine load.
- Remaining limits: performance targets are not all met. Initial layout and complex projects can exceed the 250ms heartbeat target, and private memory on large real projects can exceed 2GiB. The 50MB source test used multiline comments, not arbitrary dense objects. Official generation and in-game behavior were not tested; no public upload.

## 2.11.8 — 2026-10-19 (local portable build)

- Reuses one identity/reference analysis across missile repair validation. Debug-only repairs avoid unrelated Unit/Weapon workspaces; final identity checks parse changed files while keeping complete commit-time input checks.
- Adds stage progress, cancellation and safe closing during scan/preview. Saving rechecks the preview; details show required related movement drafts, before/after values and affected files, preserving unrelated drafts.
- Shared missile speed/acceleration planning loads the data it actually needs and retains existing motion, numeric and final-reference checks. Unique new clones remain unchanged; unreferenced old duplicate clones can still be repaired.
- Full-size temporary copies verified 13 repairs, a 15-operation dependency group and an explicit 17-operation group through apply/restore. Schema9/10 and runtime dependencies are unchanged. Supplied Mod files were preserved; no official generation, game run or GitHub upload.

## 2.11.7 — 2026-10-18 (local portable build)

- Fixes missile clones retaining the original ClassNameForDebug and causing "Duplicate weapon debug name". New clones receive independent declaration names, GUIDs and debug names, with final candidate checks.
- Adds Mod tools → Repair missile clones: scan, select, preview and save repair drafts for the normal backed-up apply flow. Only confirmed duplicate tool clones change; original entities, references and movement values remain. Rescanning is idempotent.
- Available in both modes and languages. Repair drafts use schema10, preserve pre-upgrade copies and are rejected by older readers. No new runtime dependency; no official generation, game run or GitHub upload.

## 2.11.6 — 2026-10-17 (local portable build)

- Missile speed and acceleration now link Ammo with the entity's default and uncontrollable configurations for single and batch edits in both modes. Fixed values synchronize; arithmetic uses independent current values. Opening preserves differences and undo restores them.
- Entity isolation respects weapon Unit scope and shared Ammo scope, preserving other Ammo users. Previews show entity/config changes; professional source links also locate the entity.
- Linked drafts participate in dependency groups, backups, failure recovery and change records. Full config paths distinguish matching speed field names during numeric restoration. Schema9 preserves pre-upgrade drafts and is rejected by older versions; unsupported structures cannot silently save partial edits.
- No new runtime dependency. Local delivery only; no GitHub upload, official generation or game run.

## 2.11.5 — 2026-10-16 (local portable build)

- Setting the damage family to AP also prepares PiercingWeapon and a valid range rule in single edits, batches and both modes. Valid existing steps remain; nil or omitted fields use 175 GRU/1 AP by default, with a dedicated rule created inside the current Mod when needed.
- Automatic values belong to the family draft for save/apply/undo, retaining unit isolation or shared-ammunition scope. Raw Index stays unchanged; long-range penetration is not automatically preserved. Existing AP can use Complete AP setup; opening projects does not rewrite historical configurations.
- Pending AP drafts can be adjusted in the distance window. Disabled, omitted and unresolved references have distinct states; long cells wrap. New schema8 drafts preserve upgrade copies and are rejected by earlier releases. No new runtime dependency.
- Local delivery; no GitHub upload, official generator or game run.

## 2.11.4 — 2026-10-09

- Two-stage ammunition/weapon safeguards: invalid scalar input cannot overwrite a valid draft; incomplete related edits can be saved, but invalid final combinations cannot be applied.
- Final candidates check simultaneous/salvo counts, positive position salvos with fire disabled, shared ammo boxes, aircraft inventory arrays and weapon deployment modules, including isolated/shared edits, batches, weapon structures and recognized source edits.
- Inline feedback includes per-shot supply. The 0.1 s tick, 0.001 supply threshold and missing position-salvo defaults remain unverified references and only produce warnings. No silent corrections.
- No new runtime dependency or draft format. No official generator/game verification. Compiler environment/result handling is outside this release.

## 2.11.3 — 2026-10-08 (local portable build)

- Added **Show in workspace** in Professional mode for units, weapons, mounts, ammunition, divisions, strategic formations and rules. Parameter rows have compact source buttons, with context menus on business lists.
- Reuses source windows and tabs, resolves locations in the current buffer and selects the code. Ambiguous sources offer a choice; missing targets are explained. Added **Return to source page**.
- Preserves source edits and business-page state, distinguishes form drafts and shared source, and never automatically applies or generates. No new runtime dependency or draft format.

## 2.11.2 — 2026-10-07

- Added professional **Game rules → Distance and scale** editing for the selected Mod's global LBU-to-GRU factor. Requires a positive numeric literal and an unambiguous existing structure. Uses drafts, preview, backup and recovery without automatically rewriting speeds, ranges or models.
- No new runtime dependencies or data formats; existing drafts and backups remain supported. In-game scale behavior has not been tested.
- Added individual and batch road speed multiplier editing in both modes. Renamed Maximum road speed to Displayed road speed; the multiplier and displayed value are edited independently.

## 2.11.1 — 2026-10-05 (local portable build)

- Delete existing units from any source without requiring an editor creation backup. Cancel creation and undo pending deletion remain available.
- Professional force deletion can keep unresolved references and accept unverified scope. Previews, results and formal logs report residuals; locate references in the source workspace.
- Scan NDF files in custom folders and apply precise reference cleanup/replacements with backup restoration. Shared resources are retained. Target identity, baselines, valid replacements and source-draft coordination remain enforced.
- New deletion drafts use schema7, payload v2 and unit history v2. Older versions refuse these formats; legacy v1 deletion drafts retain strict provenance checks. Removed registration numbers stay reserved.
- Verified with synthetic projects, without the official generator or game. Residual references may prevent generation or loading. Existing source-workspace preview limitations remain.

## 2.11-preview.2 — 2026-10-04 (local optimization preview)

- Corrected unrelated tab baselines after apply, encoding-conversion scope, and edits made while saving. Every NDF under the selected Mod remains editable.
- Batched and streamed draft saves, background analysis, content-based index reuse and incremental trees; search streams batches into complete, paged results. Ctrl+A selects the current page only.
- Added aligned change blocks, change navigation, narrow single-column comparisons, replacement previews and batch undo, definition selection, lazy tab restoration, three-way navigation and a backup overview.
- Independent business drafts can be applied separately. Check and apply use the same source candidate, with recognized aviation combinations and baseline-aware rule checks. Unsupported semantics remain explicit; this is not a complete compiler or reference graph.
- Validation used synthetic projects. Schema6 and old-reader protection remain. Large files can still require substantial memory. Clean Windows, real cross-monitor DPI/IME, restricted-account/disk-full hardware tests and in-game effects remain unverified.

## 2.11-preview.1 — 2026-10-04 (local preview)

- Added an embedded developer workspace for every NDF and accompanying CSV recursively under the selected Mod root, including projects without recognized business modules. Includes tabs, new NDF files, search/selected replacement, outline, partial completion and definition/text-usage navigation.
- Schema6 source drafts support automatic saving, reopening, three-way review, grouped comparison/apply, source backups and interrupted-transaction recovery. File dependencies and project writes coordinate with form editing; existing reference/field tools remain available.
- Chinese/English, seven themes and adaptive layouts. AvalonEdit (MIT) is bundled. Review unverified semantics before applying; large files reduce analysis and can consume substantial memory. Complete cross-file business validation, clean-Windows deployment, actual DPI/IME and game behavior remain unverified. Delivered locally; not uploaded to GitHub.

## 2.10.1 — 2026-10-03

- Added fixed-wing altitude, minimum altitude, turn radius, pitch, roll, roll rate and evacuation angle, plus helicopter normal / near-ground altitude and climb speed. Advanced attitude parameters appear in Professional mode.
- The existing maximum-speed control synchronizes generic and aircraft movement speeds, including batch edits, linked drafts and restoration of original differences.
- Final previews validate altitude combinations, the current Mod ceiling, baselines and linked drafts. Aviation drafts use schema 5; old drafts remain readable and older versions reject the new format. New quantities participate in 2.10 numeric restoration with aviation combination checks.
- Retains 2.10-preview.6 change-record features. Separate entry altitude, attack strategies and global ceiling editing are outside this release. In-game effects have not been verified.

## 2.10-preview.6 — 2026-10-03

- Added standalone additions/removals of known scalar fields inside existing named objects. New fields use recorded values, deletion checks the target line, and satisfied additions are not duplicated. Existing quantities keep the global policy.
- Combines with existing numeric, MAP and dictionary restoration while retaining unrelated target fields, line endings, indentation and comments. Details show presence changes and full field paths; independent reopening, application receipts and recovery remain supported.
- Portable record, receipt and review formats are unchanged. This iteration focuses on common changes; complex module/reference/identity adaptation and uncommon conflicts remain deferred. Existing write and backup protections stay in place.

## 2.10-preview.5 — 2026-10-01

- Known NDF string/enum conflicts now offer individual Keep target value / Use recorded value choices for country, role, coalition and factory fields in existing named declarations. Multiple conflicts are handled separately; numeric edits keep the single global policy.
- Decisions bind the field and all three original values. Target changes invalidate them; references, registration identities, unknown fields and structural edits cannot be forced. Kept target values remain explicitly omitted recorded changes, with saved progress, reopening and recovery.
- NDF choices use version 4 receipts and version 2 review sessions. Old formats remain readable and the portable record format is unchanged. Use this or a later compatible version for these new receipts/sessions; other operations keep their existing formats.
- Unified content/conflict labels, full selected field paths and selection visibility after window resizing. Complex identity adaptation and automatic reassignment remain unimplemented; official generation and in-game behavior are unverified.

## 2.10-preview.4 — 2026-10-01

- Added stable-key restoration for known quantity MAPs, including mixed value edits, additions and removals. Existing quantities follow the global policy; added keys retain their recorded value, while removal verifies the new baseline. Unrelated target entries and text survive.
- Supports standalone entry lines, trailing separators, target line endings/indentation and already-satisfied entries. Unknown keys, complex structures, occupied keys or changed deletion targets still block the whole group.
- Details show MAP additions/removals, full field paths and conflict values; failed object mappings retain available numeric details. UnitIds/DivisionIds remain registration identities, with no quantity arithmetic; registration-number and known-MAP duplicate checks are extended.
- Record, review-progress and receipt formats remain unchanged. MAP structural changes stay together. Automatic identity reassignment and complex list/module adaptation are not implemented; official generation, game testing and upload were not performed.

## 2.10-preview.3 — 2026-10-01

- TOKEN dictionaries merge by text column, retaining other upstream languages, row order, line endings and encoding. Concurrent edits to the same cell offer explicit keep-target or use-recorded choices.
- Retained target text is reported as an omitted recorded change and stored in version 3 receipts, with reopening and recovery support. Numeric changes still use one global policy.
- Added Review and progress to explicitly save/load pending mappings, deferred groups and text choices. Saves retain prior snapshots; changed target files or receipts invalidate old choices.
- Portable record format and old-receipt reading remain compatible; targets processed by this version require this or a later compatible version. Improved conflict details at narrow sizes and scaling. Complex mechanism adaptation and automatic identity reassignment are not implemented; official generation and in-game behavior remain unverified.

## 2.10-preview.2 — 2026-10-01

- Added explicit object mapping for known quantity-only changes when an existing object was renamed or moved. Choose same-type candidates from the target Mod and review results; target identities, references and unrelated content stay intact.
- Added defer/include dependency groups and partial continuation for fully understood quantity-only records. Structural, resource and unknown relationships stay together. Completed groups are not recalculated; remaining work and applied mappings are stored in version 2 receipts.
- Continue reading preview.1 change files and receipts. Recover batches newest first; external changes or a different package/policy block continuation. Failed later batches preserve earlier successful work.
- Fixed review details for failed numeric calculations and incorrect complete-status reporting after external edits. No automatic identifier reassignment, official generation, game execution or online publishing was performed.

## 2.10-preview.1 — 2026-10-01

- Added Change records and restore: compare an existing Mod against a baseline folder or official base.zip, preserve net changes including source text, resources, additions and deletions, and export/reopen one independent `.wlmtchanges` file.
- One global ratio/difference policy; preview supported numeric, object and TOKEN-dictionary changes on a new baseline while retaining unrelated upstream content. Unknown structures and missing baseline evidence remain explicit.
- Whole-record transactions, backups/recovery, external-change checks and duplicate-application protection. UI operations checked in both languages, two themes and narrow layouts.
- Local preview: advanced object mapping, identifier reassignment and partial dependency-group application are not available. Official generation and in-game behavior remain unverified. UpdateMod is not invoked.

## 1.9.21 — 2026-09-29

- Added **Distance rules and damage lookup** to Weapons/Ammunition. Basic mode edits recognized kinetic AP intervals; Professional mode also edits AP per step or selects existing rules. Changes such as 175→500 isolate references within the selected scope.
- Professional Game rules now edits physical/suppression matrices and shared distance steps: exact cells and index ranges, set/multiply/add/bounds, zero preservation, previews and full reference chains.
- Static coefficients can be queried against all four armor sides of a Mod unit. Formal files, unapplied drafts and final combat damage are distinguished. Maximum-range penetration is not automatically preserved.
- New operations use draft schema 4, combined validation, backups and failure recovery. Independent Ammo projects retain their default entry; damage data refreshes after applying. Modes and bilingual UI were verified.
- Family/index structure expansion, suppression mapping and global penetration algorithm editing are outside this release. Official generation and in-game verification were not run.

## 1.9.20 — 2026-09-28

- Added **Mobility and endurance → Supply → Supply capacity** to Units in both modes and languages, including fixed-value, percentage and professional formula batch edits.
- Uses existing drafts, previews, backups and failure recovery. Edits only existing direct numeric values on selected units; missing, ambiguous or expression-based fields remain unavailable. Supply rates and ammunition costs are unchanged.
- Official generation and in-game verification were not run.

## 1.9.19 — 2026-09-28

- Professional mode covers 35 audited Ammo parameters: controlled insertion for 5 existing fields and 30 new boolean, numeric and reference editors. Omitted values and explicit False remain distinct.
- Missing fire-and-forget, multiple members and nested hit-rule fields work with shared Ammo batches, local weapon copies and slot Ammo drafts. Omitted numbers are not treated as zero in formulas.
- Adds current-Mod resource choices, image preview, explicit description-tag review and field search. Bilingual controls share the existing layout, with technical details on demand.
- Draft schema 3 protects new operations from older releases. Applying rechecks structures and resources and retains backup/recovery. Existing weapon-slot preview limits remain; official generation and in-game effects have not been verified.

## 1.9.18 — 2026-09-26

- Fix custom emblems missing from the texture bank despite having a PNG and texture declaration. The image, declaration, Normal-state registration and division reference now share one recoverable transaction.
- Repair previously applied custom emblems by keeping the current image in **Name and emblem**, adding the draft and applying it. Existing PNGs, keys and names are preserved, and repeated repairs do not duplicate registrations. Regenerate the complete Mod afterward.
- Recheck texture bank inputs and existing PNGs before committing. Missing images, duplicate keys, incorrect references and ambiguous banks block writes.
- Weapon slots retain the supported structures and preview status of 1.9.17-preview.1. Official generation and in-game validation have not been performed for this release.

## 1.9.17-preview.1 — 2026-09-26

- Adds a weapon slot editor with real addition, duplication, removal and undo, independent/shared boxes, local isolation, an explicit shared scope and editable new-slot parameters.
- Supports controlled cross-unit transfers, compatible turret copying, initialization and disarming. Anchored instant/continuous-fire visuals are adapted; unknown structures, indexed missile consumers and infantry handheld relationships are blocked.
- Integrates pending unit creation and explicit per-unit batches. Outer draft schema 2 protects against old readers; existing schema-1 drafts receive an unchanged backup.
- Synthetic tests cover composition, source conflicts, isolation and rollback. Desktop automatic approval blocked actual visual inspection of the new windows. Official generation and in-game behavior remain unverified; this is a local preview delivery.

## 1.9.16 — 2026-09-25

- Large Mods reuse the ZIP directory during loading and prepare experience validation evidence only for relevant drafts or edits. Initial refreshes are reduced, rule views and terrain editors are built when shown or expanded, and progress follows actual loading stages.
- New experience drafts use a versioned compact validation digest covering the same route, effect and shared-reference evidence. Existing drafts retain their original format; new experience drafts require 1.9.16 or a later compatible version. Experience autosave runs off the UI thread and leaving waits for the latest input to be saved.
- The Mod cache is rebuilt once after upgrading; the first rebuild and subsequent cached opens have different timings.
- Fixed unrelated edits, such as suppression damage, being blocked by existing aircraft ranges of 35/0 on ammunition such as GSHG and M134. Original ranges are preserved.
- Single, batch and local edits share range validation: a zero maximum permits a positive minimum; edited ranges with a positive maximum must remain ordered. Unchanged ranges no longer cause errors in no-op batches.

## 1.9.15 — 2026-09-24

- Faster cached opening through per-file reuse, shared source reads and shared unit choices. Cache files are saved in the background.
- Applying changes refreshes affected data without reopening the entire project, preserving navigation and editor state.
- Remaining drafts are resolved against the updated data. Fresh preview validation, byte comparisons and backups remain in place.
- If files were applied successfully but the display could not refresh, the editor asks you to reopen the project instead of applying again.
- Existing caches rebuild once after upgrading. No real mod files were changed and no generator or game validation was performed during development.

## 1.9.14 — 2026-09-24

- Fixed terrain headings appearing smaller and lighter than adjacent categories. Rules, experience and terrain now share heading styles and theme resources.
- Aligned terrain indentation and spacing. Numeric and boolean editors stay aligned when labels or parameters wrap; fields reflow in narrow spaces.
- Unified division-text section headings while preserving existing data, draft and apply workflows.
- Added same-window typography and control-position checks. Related WPF regressions passed across both languages/modes, light/dark themes and simulated layout scaling. Physical cross-monitor DPI, official generator and in-game validation were not performed.

## 1.9.13 — 2026-09-24

- Added Division text with direct local extraction of gameplay summaries and history, Chinese/English references, caching, refresh, cancellation and paragraph editing. No separate extraction tools are needed.
- Saves independent text tokens through combined division-field and UNITS.csv drafts, preserving other users of the original text. Supports name edits in the same application, preview and backup recovery. Reference-language changes preserve input; custom text is the default for all languages, without automatic translation.
- Added Terrain rules. Basic mode exposes recognized existing infantry damage-reduction combinations. Professional mode edits existing multipliers, concealment, visibility, movement-blocking, aviation and flammability fields; height remains read-only.
- Discovers terrain from the selected Mod, including terrain-only projects. Missing combinations are not zero-filled, comments are not activated, and combinations/definitions cannot be added or deleted. Duplicate keys, unsupported structures and stale submissions block writes.
- Fixed object-page content remaining visible when opening the rules page for the first time. All 120 regression tests passed; original text extraction was also verified read-only against a local game installation.
- No real Mod files were modified; official generator and in-game validation remain pending.

## 1.9.12 — 2026-09-22

- Added independent ammunition checkboxes, select-all-filtered, clear selection and hidden selection counts. Multiple checked records switch the existing right pane to a batch inspector, matching the Units workflow.
- Grouped common fields support explicit uniform values with blank mixed values. Fixed values, percentages, advanced arithmetic, limits and explicit rounding use each record's effective draft value.
- Preview every result and search the complete usage list. Ammunition edits always affect the shared object and all its users; unused ammunition and ammunition-only projects are supported.
- Reuses ammunition drafts, dependency-aware application and backup recovery. Rejects local-field overwrites, historical batch conflicts and stale files, references or drafts; preserves untouched source text and line endings.
- Removed the old weapon-mount batch window entry while retaining existing draft application/removal and backup recovery. Corrected the displayed version and retained unit picture editing.
- No real Mod files were modified; official generator and in-game validation remain pending.

## 1.9.11 — 2026-09-20

- Added a dedicated weapon batch window for selecting actual mounts across units and Weapon descriptors, with complete filtered selection, search, Mod-derived facets and hidden-selection counts.
- Supports existing inventory, mount count, visibility, Ammo replacement, turret angles, ammunition performance and behavior fields. Includes fixed/percentage edits, advanced arithmetic, explicit rounding, complete result previews and shared impact details.
- Shared ammo boxes and turrets are calculated once. Local Ammo edits isolate selected mounts; identical final configurations share copies and distinct unit values remain independent. Local copies inherit shared edits to other fields.
- Versioned batch drafts, explicit overlap replacement, dependency-aware apply, baseline/reference revalidation and recoverable multi-file transactions. New parameter edits use the final replaced Ammo; incompatible older Ammo parameter batches must be removed and previewed again.
- Apply pending unit creation before batch edits; units pending deletion cannot be edited. Preserves the 1.9.10 picture feature. No real Mods, official generator or game were used for validation.

## 1.9.10 — 2026-09-19

- Added “Change unit picture” to the unit inspector: choose an existing picture from the current Mod, or import PNG/JPEG and crop, zoom or edit circular transparency in a separate window. Aspect ratio and transparency are preserved; emblem templates are hidden.
- Existing and pending units support picture drafts and reopened previews. Custom pictures receive independent PNG files and button texture keys, affecting only the selected unit.
- PNG, texture declaration and unit reference changes use the same recoverable apply workflow, including combined creation/rename operations, conflict checks and failure recovery.
- Unit models and skins are unchanged. Generate the Mod after applying. Generator and in-game display checks have not been performed for this release.

## 1.9.9 — 2026-09-18

- New units inherit their template's verified registration path and receive sequential readable names. Professional mode can rename pending and applied units with linked reference updates, preserving GUIDs, name tokens and registration IDs. Existing registration errors can be repaired separately.
- Traits and actual abilities provides 15 trait families, including instructor/IFV roles and valid SIGINT variants. Professional mode can add, replace, remove or clear resolvable abilities from this Mod, independently of display labels.
- Cancel pending creation or delete an applied unit created by this tool after provenance checks. Reference cleanup or replacement is previewed; shared resources remain and deleted IDs are not automatically reused. Deletion drafts can be undone, and committed deletions use file-level backup restoration.
- All three features share drafts, combined previews and transactions with existing unit and experience edits. Inputs, dependencies and drafts are rechecked before commit; ambiguous or unsupported structures block affected writes.
- Validation covers synthetic transactions, rollback and WPF UI checks. No official generator or in-game validation was performed, and no real Mod was modified.

## 1.9.8 — 2026-09-17

- Game Rules adds Experience and veterancy, organized by category, route and level, with search and Chinese/English support in both editor modes.
- Edit existing level thresholds and supported numeric effects from the selected Mod. Modifier types, unknown effects, tags and untouched text are preserved; shared users and sources are listed.
- Level edits use drafts and combined multi-file previews, backups and rollback. Shared impact is rechecked before committing; route selection and numeric edits can be applied together.
- Missing SF level-zero effects, empty aircraft effects and actual custom level structures remain visible. Multiply referenced or unsupported effects are read-only; missing effects are not inserted.
- Private unit routes, expanded game level limits and automatic in-game hint updates are outside this release. Engine experience formulas have not been tested in-game.

## 1.9.7 patch1 — 2026-09-17

- Fix cross-thread access when opening the image editor or templates with an existing emblem loaded in the background. PNG encoding preserves pixels and alpha without reading decoder metadata across threads.

## 1.9.7 — 2026-09-16

- Choose valid experience packs from the current Mod in basic mode and inspect level effects.
- Retain existing-emblem selection with a searchable thumbnail gallery. Import PNG/JPEG images into a separate zoomable editor with crop, circular transparency, undo and reset.
- Ten numbered templates cover Soviet, East German, Polish geometric and Czech designs; Czech shields offer four color presets. Polish parachute/anchor designs are excluded.
- Image data and editing parameters persist in drafts. New PNG files, texture declarations and division references share transaction preview, backup and recovery.
- Enable detachable panels in Settings. Double-click workspace or expandable-group titles; close windows to dock them again.
- Some template bases are reconstructed. AssetCooker and in-game validation have not been performed for the new emblem workflow.

## 1.9.6 — 2026-09-16

- UI patch, version unchanged: nested rule categories with retained expansion/search; side-by-side Pack browsing and editing, compact list/detail navigation, explicit reference navigation and unsaved-edit protection.

- Align Mod creation buttons and add Create Mod to the welcome panel.
- Show division emblems; add country, coalition, type and draft filters; center quantity editors.
- Open filters outside the main Unit page in centered windows with retained selections and a clear action.
- Edit existing NbWeapons under weapon mounting, with the existing scope and isolation workflow.
- Add a separate strategic Pack workspace for unit, transport, experience and identifier editing, reference inspection and formation navigation. Shared edits affect all users; renaming updates references and checks collisions.
- Generate readable Pack identifiers with a mod marker and short collision suffixes.
- Organize rules into seven categories, including Air. Air capacity uses grid presets and linked card/panel sizing across three files. Card multipliers use current saved dimensions; repeated previews do not compound.
- Takeoff interval, firing during evacuation and evacuation altitude are professional-only settings.
- Synthetic transaction/recovery and WPF checks passed. In-game air layout and NbWeapons effects remain unverified in this release cycle.

## 1.9.5 — 2026-09-11

- Unit portraits appear beside the inspector heading, with a compact button in narrow panes and click-to-enlarge. Mod images take priority; official images are read and cached locally from WARNO. Missing images do not block editing.
- Create tactical divisions from templates and edit names or existing emblems. New divisions receive independent rules, costs and default decks; identity changes are saved as transactional drafts. Reopen pending creations in the creation window, then edit roster parameters after applying.
- New units can select existing Ammo for each fixed template slot, reset individual slots and see shared ammo boxes and calculated ammunition. Changed Weapons are isolated automatically; models, animations and mounts are preserved.
- Fix false dangling-Weapon errors when applying newly created units together with other weapon drafts.
## 1.9.4 — 2026-09-10

- Removed the whole-Weapon replacement picker and save button. Current Weapon and mount selection, and the existing Ammo replacement field, remain available.

## 1.9.3 — 2026-09-10

- Cache parsed data for the last successfully opened Mod. File changes, application updates or a damaged cache trigger a normal reload.
- Enable, disable or clear the cache under Settings → General. Enabled by default; changes apply on next open. The original-name cache remains separate.
- Restore current drafts from the selected Mod. Formal preview and apply continue to reread and validate source files.

## 1.9.2 — 2026-09-10

- Read and cache original names from the local WARNO installation, supporting EDat v2/v3. New packages no longer embed game-name snapshots or require extraction tools.
- Locate the game automatically, or choose its folder and refresh names in settings. Ordinary parameter editing remains available without dictionaries; load names before creating or changing names.
- Align Army General list styling and add a Type column after Country. Types follow the Mod’s strategic map-symbol categories, with Chinese/English labels and unknown values preserved.

## 1.9.1 — 2026-09-09

- More spacious list rows with vertically centered text, especially in the unit list.
- Columns size to the filtered content, targeting at least 90% fully readable entries when space permits. Narrow layouts retain minimum widths and horizontal scrolling.
- Module notes return to a larger navigation sidebar.
- Workspace content follows rounded panel edges. The application window is rounded when restored and fills the screen when maximized.

## 1.9.0 — 2026-09-09

- Reworked the production editor shell with compact navigation and global draft access; settings and mode controls now sit at the bottom left.
- Fresh or invalid theme settings default to white-blue. All seven themes and valid saved preferences are preserved.
- Units, Weapons, and Ammunition share aligned field rows with original parameter notes.
- Selecting multiple units switches the existing right inspector to batch editing. Mixed-value inputs remain empty until a target value is entered.
- Draft Overview centralizes grouped changes, partial application, and transaction backups. Existing creation, reference isolation, division, Army General, rules, and professional tools remain available.

## 1.8.7 — 2026-09-09

- Prevents multiple instances from running at once. A duplicate launch displays “Already running” and exits after dismissal.

## 1.8.6 — 2026-09-09

- Moved original parameter notes to the right of batch inputs and aligned the input controls.
- Made scrollbar thumbs thicker and easier to see and drag, including in long lists.
- Enabled vertical scrolling in the module sidebar so all modules remain accessible in smaller windows.
- Increased the main title bar height for more balanced proportions when maximized.
- Tables now adapt column widths to available space, keeping headers readable and allowing horizontal scrolling when needed.
- Fixed loss of the last edit when switching projects or closing immediately after typing. Failed saves keep the current project and input available for retry.

## 1.8.5 — 2026-09-08

- Fixed valid game constants being incorrectly reported as syntax errors.
- Added original parameter names beside editable fields for easier reference.

## 1.8.4 — 2026-09-08

- Added Game Rules editing for starting funds, player slots, and other global parameters.
- Simplified armor and vision editing in Basic mode. Air-vision values follow their original ratios; recon thresholds support presets and custom values.
- Unit specialties now support searchable tags that can be added or removed. Professional mode accepts custom identifiers.
- The Professional workbench supports editing recognized numerical parameters.

## 1.8.2 — 2026-09-08

- Added in-game ammunition names, name search, and renaming. Renaming on the Ammunition page affects every unit using that ammunition.
- Added searchable multi-select filters and a country column to Army General. Basic mode shows Chinese country names when using Chinese.
- Army General drafts and application confirmations show specific before-and-after values.
- Fixed overlapping ammunition search and filter controls and an overly narrow name column.

## 1.8.1 — 2026-09-08

- Units sharing a name can be renamed independently without affecting other units.
- Tactical divisions now sort by country.
- Switching units opens only the last manually expanded section.

## 1.8.0 — 2026-09-08

- Added a unit creation wizard: create a variant from an existing unit, optionally give it independent weapons, and add it to a selected division.
- Added Army General, tactical division, weapon, and ammunition filters, plus card parameter editing within divisions.
- Featured units and tags support search and multi-selection. Batch changes can be added directly to drafts.
- The Problems panel supports ignoring and restoring multiple entries at once.

## 1.7.1 — 2026-09-08

- Fixed automatic Mod search listing the same folder more than once.

## 1.7.0 — 2026-09-08

- Enabled editing of visible fields in Basic mode and restored the standalone Ammunition module.
- Added theme choices and custom background images.
- Drafts support multi-selection, partial application, and partial deletion. Professional batch editing supports fixed additions and subtractions.
- Army General formations display vanilla Chinese and English names. Professional mode can inspect and edit formation indices.
- Added automatic discovery of WARNO Mods in Steam. Unit and transport selection now includes filters, select-all, and clear controls.

## 1.6.0 — 2026-09-08

- Added Army General editing for company and platoon formations, units, quantities, veterancy, and transport. Add, delete, move, reorder, rename, and assign HQ status to companies and platoons.
- Added strategic pawn editing for action points, movement, combat roles, zones of control, support range, and other properties.
- Added language and default-mode settings, with Simplified Chinese and English support.
- Added the Professional Reference Workbench, field search, and before-and-after source previews.

## 1.5.0 — 2026-09-07

- Basic mode supports custom forward-deployment values and presets from the current Mod.
- Improved application preview responsiveness and reduced UI freezes while waiting.
- Tactical divisions support searching and selecting multiple transports at once.
- Unit and weapon lists include select-all-filtered, clear-selection, and selected-count controls.
- Mounted ammunition can be selected through search. Reduced problem reports caused by unrelated descriptors.

## 1.4.0

- Unit filters support matching all or any conditions. Categories, roles, and division tags use selectors.
- Added a multi-unit inspector for directly editing shared parameters.
- Added forward-deployment settings for structurally compatible units that lack them.
- Added armor, damage-type, and splash editing. ECM is displayed as a positive percentage.
- Expanded weapon, unit, and transport search and improved large candidate-list responsiveness.
- Division cost curves use separate input cells. Removed default-deck editing while retaining existing deck data.
- Added ammunition-user lookup. Fixed valid MAP data being incorrectly reported as syntax errors.

## 1.3.0

- Unit, weapon, and ammunition fields are grouped into collapsible categories. Unit filters support multi-select tags.
- Added a Problems panel separating Mod issues from editor issues, with copyable diagnostics.
- Added access to official Mod creation, generation, development launch, and upload workflows.

## 1.2.0

- Added Draft Overview to inspect before-and-after values and affected scope.
- The Ammunition page supports editing shared ammunition directly and shows linked weapon and unit counts.

## 1.1.0

- Added black-and-blue and white-and-blue themes with instant switching and saved preferences.
- Workspace panels can be resized by dragging dividers. The object list supports sorting by file and line number.

## 1.0.1

- Fixed a possible crash when opening a Mod containing a unit module.

## 1.0.0

- Open structurally compatible WARNO Mods and edit unit stats and names, weapon and ammunition parameters, and tactical division unit pools and costs.
- Apply batch values and formulas with impact previews. Weapon changes can be limited to selected units.
- Edits are automatically saved as drafts. Applying changes includes validation, backups, and restoration.
- Available as a portable Windows x64 release: extract and run.
