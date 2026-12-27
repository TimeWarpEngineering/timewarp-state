// #region Purpose
// TimeWarpState: holds the .NET JsonRequestHandler reference and dispatches JSON requests to it.
// #endregion

import {JsonRequestHandlerMethodName} from './constants.js';
import {DotNetReference} from './dot-net-reference';

export class TimeWarpState {

  // Holds the .NET instance of JsonRequestHandler
  jsonRequestHandler: DotNetReference;

  // @ts-ignore
  /**
   * Dispatches a JSON request to the .NET backend.
   * @param {string} requestTypeFullName - The full name of the request type.
   * @param {any} request - The request payload.
   */
  async DispatchRequest(requestTypeFullName: string, request: unknown) {
    if (!this.jsonRequestHandler) {
      throw new Error('jsonRequestHandler is not initialized. Add <TimeWarpJavaScriptInterop /> and wait for its first interactive render to finish.');
    }

    // Convert the request payload to a JSON string
    const requestAsJson = JSON.stringify(request);

    // Invoke the .NET method to handle the request
    await this.jsonRequestHandler.invokeMethodAsync(JsonRequestHandlerMethodName, requestTypeFullName, requestAsJson);
  }
}

export const timeWarpState = new TimeWarpState();
