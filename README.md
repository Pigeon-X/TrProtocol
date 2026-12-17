# TrProtocol

Pigeon-X 维护的 Terraria 协议库。基于 CedaryCat/TrProtocol 的 d3246324d462475ff4661118dd94be714f8e74ee，沿用 [GPL-3.0](LICENSE)。流光维度通过 Git 子模块固定本库提交，协议更新先在这里提交，再更新使用方的子模块指针。

## Terraria 1.4.6.2

服务端的 curRelease 为 329，握手仍使用 Terraria329。消息表含 CustomServerAck 165，Count 为 166，瓦片属性表长度为 754。版本字符串与游戏发行版本分别维护。1.4.6.1 客户端使用同一个协议号。

使用 .NET 10 SDK 构建。运行两个目标的测试需要相应的 .NET 运行时。

~~~sh
dotnet build src/TrProtocol/TrProtocol.csproj -c Release
dotnet run --project tests/Protocol329 -c Release -f net9.0
dotnet run --project tests/Protocol329 -c Release -f net10.0
~~~

测试覆盖固定字节帧、双向聊天、角色和世界数据、出生点、请求地图、密码框、消息编号和不完整帧。测试不连接服务器。测试代理 TrProtocol.TestAgent 不参与维度构建。