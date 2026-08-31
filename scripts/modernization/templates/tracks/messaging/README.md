# Track E — messaging

Branch: `track/messaging`

## Owns (only this track edits these paths)

- `src/OpenHardwareMonitor.Messaging/**` (this project)

Read-only for this track: `Hardware/**`, `GUI/**`, `src/OpenHardwareMonitor.Host`
(Track C), `src/OpenHardwareMonitor.Contracts`.

## What is here

- `ISnapshotPublisher` — the producer seam.
- `SnapshotSerializer` — the single JSON encoding of `ComputerSnapshotDto`, so every
  broker publishes the same bytes.
- `NullSnapshotPublisher` — default so the host runs without a broker.

## TODO

1. Implement `KafkaSnapshotPublisher` (Confluent.Kafka), `NatsSnapshotPublisher`
   (NATS.Client.Core) and `MqttSnapshotPublisher` (MQTTnet); versions are already pinned
   in `Directory.Packages.props`, just add the `PackageReference` here.
2. Publish on the cadence of the Track C host by registering the publisher as an
   `ISnapshotSink`, replacing the `timer_Tick` pull model with a push stream.
3. Decide delivery semantics per broker (keying by machine name, compaction, retention)
   and document them here.
4. Add a consumer sample plus integration tests against Testcontainers.
5. Version the payload with `SensorSchema.Version`; consumers must tolerate additive
   fields.
