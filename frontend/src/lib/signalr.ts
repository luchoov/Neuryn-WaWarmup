"use client";

import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  HttpTransportType,
  LogLevel,
} from "@microsoft/signalr";

const SIGNALR_BASE_URL =
  process.env.NEXT_PUBLIC_SIGNALR_URL ?? "http://localhost:5000";

let connection: HubConnection | null = null;

export function getWarmupConnection(accessTokenFactory: () => string | null) {
  if (!connection) {
    connection = new HubConnectionBuilder()
      .withUrl(`${SIGNALR_BASE_URL}/hubs/warmup`, {
        accessTokenFactory: () => accessTokenFactory() ?? "",
        transport: HttpTransportType.WebSockets | HttpTransportType.LongPolling,
        withCredentials: true,
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
  }

  return connection;
}

export async function startWarmupConnection(hubConnection: HubConnection) {
  if (hubConnection.state === HubConnectionState.Disconnected) {
    await hubConnection.start();
  }

  return hubConnection;
}
