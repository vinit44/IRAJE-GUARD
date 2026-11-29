import {
  HubConnectionBuilder,
  LogLevel,
} from "@microsoft/signalr";

export function createMonitoringConnection(
  onChange,
  onStatus
) {
  const connection = new HubConnectionBuilder()
    .withUrl("/hubs/monitor", {
      withCredentials: true,
    })

    .withAutomaticReconnect([
      0,
      2000,
      5000,
      10000,
    ])

    .configureLogging(LogLevel.Warning)
    .build();

  connection.on("Changed", onChange);

  connection.on("CommandExecuted", onChange);

  connection.on("HighRisk", onChange);

  connection.on("AuditUpdated", onChange);

  connection.onreconnecting(() => {
    onStatus("Reconnecting");
  });

  connection.onreconnected(() => {
    onStatus("Connected");
    onChange();
  });

  connection.onclose(() => {
    onStatus("Disconnected");
  });

  return connection;
}