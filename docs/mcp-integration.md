# MCP integration

MCP (Model Context Protocol) is a standard way for an application to expose tools and resources to compatible AI clients.

## Current status

UrsDBEngine does not include an MCP server, MCP SDK, or remote interface. Its only interface is the local CLI. The existence of this guide does not mean an MCP feature is available.

## Possible future design

An MCP integration could eventually expose a small set of explicit tools, such as listing databases or running a read-only query. Before implementation, the project would need clear rules for allowed statements, database selection, path access, error reporting, and user consent.

Any future integration should use the existing SQL validation rather than accepting arbitrary filesystem paths or claiming transaction guarantees the engine does not have. It should have separate tests and documentation.

For now, use [the CLI](../README.md#start-the-engine).
