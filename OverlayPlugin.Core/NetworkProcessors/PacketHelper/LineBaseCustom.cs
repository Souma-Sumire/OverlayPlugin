using System;
using System.Diagnostics;

namespace RainbowMage.OverlayPlugin.NetworkProcessors.PacketHelper
{
    abstract class LineBaseCustom<
        HeaderStruct_Global, PacketStruct_Global,
        HeaderStruct_CN, PacketStruct_CN,
        HeaderStruct_KR, PacketStruct_KR,
        HeaderStruct_TC, PacketStruct_TC>
        where HeaderStruct_Global : struct, IHeaderStruct
        where PacketStruct_Global : struct, IPacketStruct
        where HeaderStruct_CN : struct, IHeaderStruct
        where PacketStruct_CN : struct, IPacketStruct
        where HeaderStruct_KR : struct, IHeaderStruct
        where PacketStruct_KR : struct, IPacketStruct
        where HeaderStruct_TC : struct, IHeaderStruct
        where PacketStruct_TC : struct, IPacketStruct
    {
        protected static FFXIVRepository ffxiv;

        protected readonly Func<string, DateTime, bool> logWriter;
        protected readonly OverlayPluginLogLineConfig opcodeConfig;
        protected readonly string opcodeName;
        protected readonly ILogger logger;
        protected RegionalizedPacketHelper<
            HeaderStruct_Global, PacketStruct_Global,
            HeaderStruct_CN, PacketStruct_CN,
            HeaderStruct_KR, PacketStruct_KR,
            HeaderStruct_TC, PacketStruct_TC> packetHelper;
        protected GameRegion? currentRegion;

        protected LineBaseCustom(TinyIoCContainer container, uint logFileLineID, string logLineName, string opcodeName)
        {
            ffxiv = ffxiv ?? container.Resolve<FFXIVRepository>();
            ffxiv.RegisterNetworkParser(MessageReceived);
            ffxiv.RegisterProcessChangedHandler(ProcessChanged);

            this.opcodeConfig = container.Resolve<OverlayPluginLogLineConfig>();
            this.opcodeName = opcodeName;

            packetHelper = RegionalizedPacketHelper<
                HeaderStruct_Global, PacketStruct_Global,
                HeaderStruct_CN, PacketStruct_CN,
                HeaderStruct_KR, PacketStruct_KR,
                HeaderStruct_TC, PacketStruct_TC>.CreateFromOpcodeConfig(this.opcodeConfig, this.opcodeName);

            this.logger = container.Resolve<ILogger>();
            if (packetHelper != null && this.logger != null)
            {
                this.logger.Log(LogLevel.Info, $"[{logLineName}] Initialized PacketHelper: Global=0x{packetHelper.global.Opcode:X}, CN=0x{packetHelper.cn.Opcode:X}, KR=0x{packetHelper.kr.Opcode:X}, TC=0x{packetHelper.tc.Opcode:X}");
            }

            if (packetHelper == null)
            {
                this.logger?.Log(LogLevel.Error, $"Failed to initialize {logLineName}: Failed to create {opcodeName} packet helper from opcode configs and native structs");
                return;
            }

            var customLogLines = container.Resolve<FFXIVCustomLogLines>();
            logWriter = customLogLines.RegisterCustomLogLine(new LogLineRegistryEntry()
            {
                Name = logLineName,
                Source = "OverlayPlugin",
                ID = logFileLineID,
                Version = 1,
            });
        }

        protected virtual void ProcessChanged(Process process)
        {
            if (!ffxiv.IsFFXIVPluginPresent())
                return;

            currentRegion = null;

            if (process != null)
            {
                var gameVersion = ffxiv.GetGameVersion();
                var region = ffxiv.GetMachinaRegion();
                this.logger?.Log(LogLevel.Info, $"[LineBaseCustom] Process changed. Region: {region}, GameVersion: {gameVersion ?? "null"}. Reloading opcodes for {this.opcodeName}...");

                packetHelper = RegionalizedPacketHelper<
                    HeaderStruct_Global, PacketStruct_Global,
                    HeaderStruct_CN, PacketStruct_CN,
                    HeaderStruct_KR, PacketStruct_KR,
                    HeaderStruct_TC, PacketStruct_TC>.CreateFromOpcodeConfig(this.opcodeConfig, this.opcodeName);

                if (packetHelper != null && this.logger != null)
                {
                    var activeHelper = packetHelper[region];
                    var activeOpcode = activeHelper is PacketHelper<HeaderStruct_Global, PacketStruct_Global> h1 ? h1.Opcode
                                     : activeHelper is PacketHelper<HeaderStruct_CN, PacketStruct_CN> h2 ? h2.Opcode
                                     : activeHelper is PacketHelper<HeaderStruct_KR, PacketStruct_KR> h3 ? h3.Opcode
                                     : activeHelper is PacketHelper<HeaderStruct_TC, PacketStruct_TC> h4 ? h4.Opcode
                                     : (ushort)0;
                    this.logger.Log(LogLevel.Info, $"[LineBaseCustom] {this.opcodeName} active opcode for region {region}: 0x{activeOpcode:X} (All: Global=0x{packetHelper.global.Opcode:X}, CN=0x{packetHelper.cn.Opcode:X}, KR=0x{packetHelper.kr.Opcode:X}, TC=0x{packetHelper.tc.Opcode:X})");
                }
            }
        }

        protected virtual unsafe void MessageReceived(string id, long epoch, byte[] message)
        {
            if (packetHelper == null)
                return;

            if (currentRegion == null)
                currentRegion = ffxiv.GetMachinaRegion();

            if (currentRegion == null)
                return;

            var line = packetHelper[currentRegion.Value].ToString(epoch, message);

            if (line != null)
            {
                DateTime serverTime = ffxiv.EpochToDateTime(epoch);
                logWriter(line, serverTime);
            }
        }
    }
}
