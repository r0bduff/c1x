/**
 * Short names for the API's types (EP-Model-Viewer/ST-01). Every one points into schema.ts, which
 * is generated from openapi.json (`npm run api:generate`): never write an API shape out by hand.
 * Add a name here when the app needs another.
 */
import type { components } from './schema';

type Schemas = components['schemas'];

export type PlanSummary = Schemas['PlanSummaryDto'];
export type PlanDetail = Schemas['PlanDetailDto'];
export type ConfigureRequest = Schemas['ConfigureRequest'];
export type ConfigureResponse = Schemas['ConfigureResponseDto'];
export type Part = Schemas['PartDto'];
/** The whole build's size from the finished parts (EP-Plan-Engine CR-11): what the viewer frames and labels. */
export type Extent = Schemas['ExtentDto'];
/** A union: narrow on `kind` (`hole`, `slot`, `clip`). */
export type Cut = Schemas['CutDto'];
export type AssembleStyle = Schemas['AssembleStyle'];
export type Axis = Schemas['Axis'];
export type Vec3 = Schemas['Vec3Dto'];
export type Health = Schemas['HealthDto'];
/** One flat drawing a plan can be shown as: its title, direction and what it shows (EP-Plan-Engine CR-15). */
export type PlanView = Schemas['PlanViewDto'];
/** One thing the engine checked, with the size limit it checked against when it has one (EP-Plan-Engine CR-16). */
export type Check = Schemas['CheckDto'];
/** One value the engine adds up for the build: a single number or a table (the tote wall's rail heights). */
export type SummaryValue = Schemas['SummaryValueDto'];
