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
/** One build step: its number, title and the parts it works on. A part says which step adds it (EP-Plan-Engine CR-21). */
export type AssemblyStep = Schemas['AssemblyStepDto'];
/** What a step's picture shows (EP-Plan-Engine PE-D40), and parts it draws away from where they end up. */
export type StepPicture = Schemas['StepPictureDto'];
export type PictureMove = Schemas['PictureMoveDto'];
export type Pivot = Schemas['PivotDto'];
export type Slide = Schemas['SlideDto'];
/** The whole build's size from the finished parts (EP-Plan-Engine CR-11): what the viewer frames and labels. */
export type Extent = Schemas['ExtentDto'];
/** A union: narrow on `kind` (`hole`, `slot`, `clip`, `bevel`). */
export type Cut = Schemas['CutDto'];
export type AssembleStyle = Schemas['AssembleStyle'];
export type Axis = Schemas['Axis'];
export type Vec3 = Schemas['Vec3Dto'];
/** A library tool's stored model, and one piece of it (EP-Plan-Engine CR-38). */
export type ToolFile = Schemas['ToolFile'];
export type ToolPiece = Schemas['ToolPiece'];
export type Health = Schemas['HealthDto'];
/** One flat drawing a plan can be shown as: its title, direction and what it shows (EP-Plan-Engine CR-15). */
export type PlanView = Schemas['PlanViewDto'];
/** One thing the engine checked, with the size limit it checked against when it has one (EP-Plan-Engine CR-16). */
export type Check = Schemas['CheckDto'];
/** One input a plan declares: a union, narrow on `type` (`number`, `choice`, `bool`, `catalog-ref`). */
export type PlanInput = Schemas['InputDto'];
/** A named group of inputs, in the plan's order; `collapsed` ones start closed (EP-Plan-Engine CR-19). */
export type InputGroup = Schemas['InputGroupDto'];
/** What the engine did to a value it was sent (snapped, clamped, invalid, ignored), with the value it used. */
export type InputNotice = Schemas['InputNoticeDto'];
/** An error (the engine can't build it) or a warning, naming the input it is about when it is about one. */
export type ValidationMessage = Schemas['ValidationMessageDto'];
/** The catalogue rows the engine used for an answer, by catalogue and id. */
export type ReferenceSnapshot = Schemas['ReferenceSnapshotDto'];
/** One value the engine adds up for the build: a single number or a table (the tote wall's rail heights). */
export type SummaryValue = Schemas['SummaryValueDto'];
/** The build's shopping list: groups of lines with prices in cents and store links, and the estimate (EP-Plan-Engine CR-25). */
export type Shopping = Schemas['ShoppingDto'];
export type ShoppingLine = Schemas['ShoppingLineDto'];
/** One start-from size a plan offers: its name, a label, and the inputs it sets (EP-Plan-Engine CR-26). */
export type CommonSize = Schemas['CommonSizeDto'];
export type SupportRequest = Schemas['SupportRequest'];
export type SupportReply = Schemas['SupportSubmissionDto'];
/** A plan this device can show us a build of (EP-Site-Shell/ST-16). */
export type SharePlan = Schemas['SharePlanDto'];
/** A build saved on this device, as My plans returns it. */
export type MeBuild = Schemas['MeBuildDto'];
