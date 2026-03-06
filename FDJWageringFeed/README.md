# Wagering Feed Consumer

This project implements a .NET background service that connects to a WebSocket wagering feed, processes incoming messages, and persists `BetPlaced` events through a repository.

The solution is structured into **Domain**, **Feed**, and **Infrastructure** layers to keep responsibilities separated and the codebase maintainable.

The WebSocket client is abstracted behind `IWebSocketClient` and a factory, allowing the consumer to remain decoupled from the concrete implementation and making unit testing straightforward.

The consumer supports fragmented WebSocket messages, uses `ArrayPool<byte>` to reduce allocations, and includes retry logic with exponential backoff to handle connection failures.

Unit tests cover the main behaviours including valid bet processing, malformed JSON handling, invalid payloads, and end-of-feed termination.

For higher throughput scenarios, incoming messages could be published to a message broker such as **Apache Kafka** instead of being persisted directly, enabling better scalability and decoupled processing.
