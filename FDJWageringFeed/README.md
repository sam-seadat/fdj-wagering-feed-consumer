# FDJ Wagering Feed Consumer

## Overview

This is a small ASP.NET Core API that consumes the wagering WebSocket feed and keeps track of each customer's **total StandToWin**. The API can be queried at any time during feed processing.

The goal was to keep the implementation simple while paying attention to **performance, thread safety, and clean structure**.

The project targets **.NET 10**.

---

## Running the project

Requirements:

* .NET 10 SDK

Run:

```
dotnet restore
dotnet run
```

The service will start and automatically connect to the wagering feed.

---

## API

```
GET /customer/{customerId}/stats
```

Example:

```
curl http://localhost:5000/customer/5/stats
```

Example response:

```json
{
  "customerId": 5,
  "name": "John Smith",
  "totalStandToWin": 54.65
}
```

---

## Implementation Notes

Some design choices made for this exercise:

* **Encoding note - Using UTF8**
The specification mentions using Encoding.Unicode when decoding WebSocket messages. 
In practice the feed appears to send UTF-8 encoded JSON payloads, and decoding with Encoding.Unicode resulted in invalid JSON during testing. 
For that reason the consumer decodes messages using UTF-8.

* **Aggregation during ingestion**
  Customer totals are calculated when `BetPlaced` messages arrive so API queries remain **O(1)**.

* **Thread safety**
  A `ConcurrentDictionary` is used since the WebSocket consumer runs in the background while the API may read data concurrently.

* **WebSocket fragmentation**
  Frames are accumulated until `EndOfMessage` before attempting JSON deserialization.

* **Reduced allocations**
  `ArrayPool<byte>` is used for WebSocket buffers to reduce GC pressure.

* **Efficient dictionary access**
  `TryGetValue` is used instead of `ContainsKey` + indexing.

* **Money calculations**
  `decimal` is used for all monetary values to avoid floating point precision issues.

Configuration such as the feed URL and candidate ID are stored in `appsettings.json` rather than hardcoded.

---

## Assumptions / Trade-offs

* The bet store is **in-memory** for simplicity. In production this would likely be replaced by something like Redis or a streaming pipeline.
* Error handling is basic but isolates message failures so the feed consumer continues running.
* JSON is currently parsed via `JsonSerializer`. For higher throughput this could be optimized further using `Utf8JsonReader`.

---

## Possible Improvements

If this were taken further:

* persistent or distributed storage for bet aggregation
* metrics / health checks for observability
* more robust retry policies for the customer API
* separating feed ingestion and processing using channels or a queue
